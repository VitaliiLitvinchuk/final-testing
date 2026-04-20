using AutoFixture;
using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using System.Net;
using System.Net.Http.Json;
using Xunit;
namespace Hospital.Tests;

[Collection("Postgres")]
public class WebAppFactoryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly PostgresFixture _dbFixture;
    private readonly Fixture _autoFixture = new Fixture();

    public WebAppFactoryTests(WebApplicationFactory<Program> factory, PostgresFixture dbFixture)
    {
        _dbFixture = dbFixture;
        
        // Add behaviors to resolve circular references in AutoFixture
        _autoFixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => _autoFixture.Behaviors.Remove(b));
        _autoFixture.Behaviors.Add(new OmitOnRecursionBehavior(1));

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing DbContext registration
                services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
                services.RemoveAll(typeof(AppDbContext));

                // Re-add with the Testcontainers connection string
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(_dbFixture.Container.GetConnectionString()));
            });
        });
        
        _client = _factory.CreateClient();
    }

    private Patient BuildPatient(string bloodType = "A+") =>
        _autoFixture.Build<Patient>()
            .With(p => p.Id, 0)
            .With(p => p.BloodType, bloodType)
            .With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-25))
            .Without(p => p.MedicalRecords)
            .Create();

    private Doctor BuildDoctor(string? specialization = null, bool? isAvailable = null)
    {
        var builder = _autoFixture.Build<Doctor>()
            .With(d => d.Id, 0)
            .With(d => d.LicenseNumber, $"LIC-{Guid.NewGuid():N}"[..16])
            .Without(d => d.MedicalRecords);
            
        if (specialization != null)
            builder = builder.With(d => d.Specialization, specialization);
        if (isAvailable.HasValue)
            builder = builder.With(d => d.IsAvailable, isAvailable.Value);
            
        return builder.Create();
    }

    [Fact]
    public async Task CreatePatient_ValidData_Returns201()
    {
        var patient = BuildPatient("A+");

        var response = await _client.PostAsJsonAsync("/api/patients", patient);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<Patient>();
        created.ShouldNotBeNull();
        created.FirstName.ShouldBe(patient.FirstName);
    }

    [Fact]
    public async Task CreatePatient_InvalidBloodType_Returns400()
    {
        var patient = _autoFixture.Build<Patient>()
            .With(p => p.Id, 0)
            .With(p => p.BloodType, "INVALID")
            .With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-25))
            .Without(p => p.MedicalRecords)
            .Create();

        var response = await _client.PostAsJsonAsync("/api/patients", patient);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRecord_ValidData_Returns201()
    {
        // First create patient and doctor
        var patient = BuildPatient("O+");
        var pResponse = await _client.PostAsJsonAsync("/api/patients", patient);
        pResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdP = await pResponse.Content.ReadFromJsonAsync<Patient>();
        
        var doctor = BuildDoctor();
        var dResponse = await _client.PostAsJsonAsync("/api/doctors", doctor);
        dResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdD = await dResponse.Content.ReadFromJsonAsync<Doctor>();
        
        var record = new MedicalRecord
        {
            PatientId = createdP!.Id,
            DoctorId = createdD!.Id,
            Diagnosis = "Flu",
            Treatment = "Rest",
            VisitDate = DateTime.UtcNow,
            FollowUpDate = DateTime.UtcNow.AddDays(7)
        };

        var response = await _client.PostAsJsonAsync("/api/records", record);
        
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateRecord_NonExistentPatient_Returns400()
    {
        var record = new MedicalRecord
        {
            PatientId = 9999, // Doesn't exist
            DoctorId = 1,
            Diagnosis = "Flu",
            VisitDate = DateTime.UtcNow
        };

        var response = await _client.PostAsJsonAsync("/api/records", record);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    
    [Fact]
    public async Task GetPatientWithHistory_ReturnsRecords()
    {
        // Create patient
        var pResponse = await _client.PostAsJsonAsync("/api/patients", BuildPatient("A-"));
        pResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdP = await pResponse.Content.ReadFromJsonAsync<Patient>();

        // Create doctor
        var dResponse = await _client.PostAsJsonAsync("/api/doctors", BuildDoctor());
        dResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdD = await dResponse.Content.ReadFromJsonAsync<Doctor>();
        
        // Create medical record
        var record = new MedicalRecord
        {
            PatientId = createdP!.Id,
            DoctorId = createdD!.Id,
            Diagnosis = "Flu",
            VisitDate = DateTime.UtcNow
        };
        var rResponse = await _client.PostAsJsonAsync("/api/records", record);
        rResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        
        // Act
        var getResponse = await _client.GetAsync($"/api/patients/{createdP.Id}");
        
        // Assert
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var fetchedP = await getResponse.Content.ReadFromJsonAsync<Patient>();
        fetchedP.ShouldNotBeNull();
        fetchedP.MedicalRecords.ShouldNotBeEmpty();
        fetchedP.MedicalRecords.First().Diagnosis.ShouldBe("Flu");
    }
    
    [Fact]
    public async Task GetDoctors_FilterBySpecialization_ReturnsFiltered()
    {
        await _client.PostAsJsonAsync("/api/doctors", BuildDoctor("Cardiology"));
        await _client.PostAsJsonAsync("/api/doctors", BuildDoctor("Neurology"));
            
        var response = await _client.GetFromJsonAsync<List<Doctor>>("/api/doctors?specialization=Cardiology");
        
        response.ShouldNotBeNull();
        // It might be more than 1 if other tests ran, but all returned should be Cardiology
        response.ShouldNotBeEmpty();
        response.All(d => d.Specialization == "Cardiology").ShouldBeTrue();
    }
    
    [Fact]
    public async Task GetDoctors_FilterByAvailability_ReturnsFiltered()
    {
        await _client.PostAsJsonAsync("/api/doctors", BuildDoctor(isAvailable: true));
        await _client.PostAsJsonAsync("/api/doctors", BuildDoctor(isAvailable: false));
            
        var response = await _client.GetFromJsonAsync<List<Doctor>>("/api/doctors?isAvailable=true");
        
        response.ShouldNotBeNull();
        response.ShouldNotBeEmpty();
        response.All(d => d.IsAvailable).ShouldBeTrue();
    }

    [Fact]
    public async Task GetPatientRecords_ReturnsSuccessfully()
    {
        // 1. Create patient
        var pResponse = await _client.PostAsJsonAsync("/api/patients", BuildPatient());
        var createdP = await pResponse.Content.ReadFromJsonAsync<Patient>();

        // 2. Create doctor
        var dResponse = await _client.PostAsJsonAsync("/api/doctors", BuildDoctor());
        var createdD = await dResponse.Content.ReadFromJsonAsync<Doctor>();

        // 3. Create record
        var record = new MedicalRecord
        {
            PatientId = createdP!.Id,
            DoctorId = createdD!.Id,
            Diagnosis = "Specific Diagnosis",
            VisitDate = DateTime.UtcNow
        };
        await _client.PostAsJsonAsync("/api/records", record);

        // 4. Act
        var response = await _client.GetFromJsonAsync<List<MedicalRecord>>($"/api/patients/{createdP.Id}/records");

        // 5. Assert
        response.ShouldNotBeNull();
        response.ShouldNotBeEmpty();
        response.Any(r => r.Diagnosis == "Specific Diagnosis").ShouldBeTrue();
    }

    [Fact]
    public async Task GetDoctorPatients_ReturnsSuccessfully()
    {
        // 1. Create patient
        var pResponse = await _client.PostAsJsonAsync("/api/patients", BuildPatient());
        var createdP = await pResponse.Content.ReadFromJsonAsync<Patient>();

        // 2. Create doctor
        var dResponse = await _client.PostAsJsonAsync("/api/doctors", BuildDoctor());
        var createdD = await dResponse.Content.ReadFromJsonAsync<Doctor>();

        // 3. Create record
        var record = new MedicalRecord
        {
            PatientId = createdP!.Id,
            DoctorId = createdD!.Id,
            Diagnosis = "Visit",
            VisitDate = DateTime.UtcNow
        };
        await _client.PostAsJsonAsync("/api/records", record);

        // 4. Act
        var response = await _client.GetFromJsonAsync<List<Patient>>($"/api/doctors/{createdD.Id}/patients");

        // 5. Assert
        response.ShouldNotBeNull();
        response.ShouldNotBeEmpty();
        response.Any(p => p.Id == createdP.Id).ShouldBeTrue();
    }

    [Fact]
    public async Task SearchPatients_ReturnsFilteredResults()
    {
        // 1. Create unique patients
        var p1 = BuildPatient(); p1.FirstName = "UniqueX";
        var p2 = BuildPatient(); p2.FirstName = "OtherY";
        await _client.PostAsJsonAsync("/api/patients", p1);
        await _client.PostAsJsonAsync("/api/patients", p2);

        // 2. Act
        var response = await _client.GetFromJsonAsync<List<Patient>>("/api/patients/filter?name=UniqueX");

        // 3. Assert
        response.ShouldNotBeNull();
        response.ShouldNotBeEmpty();
        response.All(p => p.FirstName.Contains("UniqueX")).ShouldBeTrue();
        response.Any(p => p.FirstName == "OtherY").ShouldBeFalse();
    }
}
