using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Json;
using Xunit;

namespace Hospital.Tests;

[Collection("Postgres")]
public class DebugTest
{
    private readonly HttpClient _client;
    private readonly PostgresFixture _dbFixture;

    public DebugTest(PostgresFixture dbFixture)
    {
        _dbFixture = dbFixture;
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
                services.RemoveAll(typeof(AppDbContext));
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(_dbFixture.Container.GetConnectionString()));
            });
        });
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Debug_CreateRecord_ShowsError()
    {
        // Create patient
        var patient = new Patient { FirstName = "Test", LastName = "Pat", BloodType = "A+", DateOfBirth = DateTime.UtcNow.AddYears(-30) };
        var pRes = await _client.PostAsJsonAsync("/api/patients", patient);
        var pBody = await pRes.Content.ReadAsStringAsync();
        Console.WriteLine($"Patient response: {pRes.StatusCode} - {pBody}");
        var createdP = await _client.PostAsJsonAsync("/api/patients", patient);

        // Create doctor
        var doctor = new Doctor { FirstName = "Doc", LastName = "Test", Specialization = "Gen", LicenseNumber = $"DBG-{Guid.NewGuid():N}"[..12] };
        var dRes = await _client.PostAsJsonAsync("/api/doctors", doctor);
        var dBody = await dRes.Content.ReadAsStringAsync();
        Console.WriteLine($"Doctor response: {dRes.StatusCode} - {dBody}");

        // Get actual IDs
        var patients = await _client.GetFromJsonAsync<List<Patient>>("/api/patients");
        var doctors = await _client.GetFromJsonAsync<List<Doctor>>("/api/doctors");
        var pId = patients!.Last().Id;
        var dId = doctors!.Last().Id;
        Console.WriteLine($"Using PatientId={pId}, DoctorId={dId}");

        // Create record
        var record = new MedicalRecord
        {
            PatientId = pId,
            DoctorId = dId,
            Diagnosis = "Test",
            Treatment = "Rest",
            VisitDate = DateTime.UtcNow,
            FollowUpDate = DateTime.UtcNow.AddDays(7)
        };
        var rRes = await _client.PostAsJsonAsync("/api/records", record);
        var rBody = await rRes.Content.ReadAsStringAsync();
        Console.WriteLine($"Record response: {rRes.StatusCode} - {rBody}");
    }
}
