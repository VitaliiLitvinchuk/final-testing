using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Hospital.Tests;

public class UnitTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task AddPatient_InvalidBloodType_ThrowsArgumentException()
    {
        using var context = CreateInMemoryContext();
        var repository = new PatientRepository(context);
        
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-20),
            BloodType = "C+" // Invalid
        };

        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(patient));
    }


    [Theory]
    [InlineData("A+")]
    [InlineData("A-")]
    [InlineData("B+")]
    [InlineData("B-")]
    [InlineData("AB+")]
    [InlineData("AB-")]
    [InlineData("O+")]
    [InlineData("O-")]
    public async Task AddPatient_ValidBloodTypes_AllAccepted(string bloodType)
    {
        using var context = CreateInMemoryContext();
        var repository = new PatientRepository(context);
        
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-20),
            BloodType = bloodType
        };

        await repository.AddAsync(patient);
        var saved = await context.Patients.FindAsync(patient.Id);
        saved.ShouldNotBeNull();
        saved.BloodType.ShouldBe(bloodType);
    }


    [Fact]
    public async Task AddPatient_FutureDateOfBirth_ThrowsArgumentException()
    {
        using var context = CreateInMemoryContext();
        var repository = new PatientRepository(context);
        
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddDays(1), // Future date
            BloodType = "A+"
        };

        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(patient));
    }


    [Fact]
    public async Task AddPatient_PastDateOfBirth_Succeeds()
    {
        using var context = CreateInMemoryContext();
        var repository = new PatientRepository(context);
        
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddDays(-1), // Past date
            BloodType = "A+"
        };

        await repository.AddAsync(patient);
        var saved = await context.Patients.FindAsync(patient.Id);
        saved.ShouldNotBeNull();
    }


    [Fact]
    public async Task AddRecord_FollowUpBeforeVisit_ThrowsArgumentException()
    {
        using var context = CreateInMemoryContext();
        var repository = new MedicalRecordRepository(context);
        
        var record = new MedicalRecord
        {
            PatientId = 1,
            DoctorId = 1,
            Diagnosis = "Test",
            VisitDate = DateTime.UtcNow,
            FollowUpDate = DateTime.UtcNow.AddDays(-1) // Before visit
        };

        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(record));
    }


    [Fact]
    public async Task AddRecord_FollowUpAfterVisit_ThrowsBecauseMissingEntities()
    {
        using var context = CreateInMemoryContext();
        var repository = new MedicalRecordRepository(context);
        
        var record = new MedicalRecord
        {
            PatientId = 1,
            DoctorId = 1,
            Diagnosis = "Test",
            VisitDate = DateTime.UtcNow,
            FollowUpDate = DateTime.UtcNow.AddDays(1) // After visit
        };

        // NEW FLOW: Checks for patient/doctor existence
        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(record));
    }


    [Fact]
    public async Task AddRecord_NullFollowUp_ThrowsBecauseMissingEntities()
    {
        using var context = CreateInMemoryContext();
        var repository = new MedicalRecordRepository(context);
        
        var record = new MedicalRecord
        {
            PatientId = 1,
            DoctorId = 1,
            Diagnosis = "Test",
            VisitDate = DateTime.UtcNow,
            FollowUpDate = null
        };

        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(record));
    }

    [Fact]
    public async Task AddDoctor_DuplicateLicense_ThrowsArgumentException()
    {
        using var context = CreateInMemoryContext();
        var repository = new DoctorRepository(context);
        
        var doctor1 = new Doctor
        {
            FirstName = "Doc1",
            LastName = "Test",
            LicenseNumber = "LIC-123",
            Specialization = "General"
        };
        var doctor2 = new Doctor
        {
            FirstName = "Doc2",
            LastName = "Test",
            LicenseNumber = "LIC-123", // Duplicate
            Specialization = "General"
        };

        await repository.AddAsync(doctor1);
        await Should.ThrowAsync<ArgumentException>(() => repository.AddAsync(doctor2));
    }

}
