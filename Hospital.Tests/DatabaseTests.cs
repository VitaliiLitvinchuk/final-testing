using System.Net;
using System.Net.Http.Json;
using AutoFixture;
using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Hospital.Tests;

[Trait("Category", "Integration")]
[Collection("Postgres")]
public class DatabaseTests : IAsyncLifetime
{
    private readonly PostgresFixture _fixture;
    private readonly Fixture _autoFixture = new Fixture();

    public DatabaseTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        
        _autoFixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => _autoFixture.Behaviors.Remove(b));
        _autoFixture.Behaviors.Add(new OmitOnRecursionBehavior(1));
    }

    public async ValueTask InitializeAsync()
    {
        await _fixture.CleanDatabaseAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task ForeignKey_RecordWithNonExistentPatient_Throws()
    {
        using var context = _fixture.CreateDbContext();

        var record = new MedicalRecord
        {
            PatientId = 9999,
            DoctorId = 9999,
            VisitDate = DateTime.UtcNow
        };

        context.MedicalRecords.Add(record);
        var exception = await Should.ThrowAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
        exception.ShouldNotBeNull();
    }

    [Fact]
    public async Task UniqueConstraint_DuplicateLicenseNumber_Throws()
    {
        using var context = _fixture.CreateDbContext();

        var doctor1 = _autoFixture.Build<Doctor>()
            .With(d => d.LicenseNumber, "LIC-123")
            .Without(d => d.MedicalRecords).Create();
            
        var doctor2 = _autoFixture.Build<Doctor>()
            .With(d => d.LicenseNumber, "LIC-123")
            .Without(d => d.MedicalRecords).Create();

        context.Doctors.Add(doctor1);
        await context.SaveChangesAsync();
        context.Doctors.Add(doctor2);

        await Should.ThrowAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CascadeDelete_DeletingPatient_RemovesRecords()
    {
        using var context = _fixture.CreateDbContext();
        
        var doctor = _autoFixture.Build<Doctor>().Without(d => d.MedicalRecords).Create();
        var patient = _autoFixture.Build<Patient>()
            .With(p => p.BloodType, "A+")
            .With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-20))
            .Without(p => p.MedicalRecords).Create();
            
        context.Doctors.Add(doctor);
        context.Patients.Add(patient);
        await context.SaveChangesAsync();
        
        var record = new MedicalRecord
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            VisitDate = DateTime.UtcNow
        };
        context.MedicalRecords.Add(record);
        await context.SaveChangesAsync();

        // Act
        context.Patients.Remove(patient);
        await context.SaveChangesAsync();

        // Assert
        var records = await context.MedicalRecords.ToListAsync();
        records.ShouldBeEmpty();
    }

    [Fact]
    public async Task ChronologicalQuery_RecordsOrderedByVisitDate()
    {
        using var context = _fixture.CreateDbContext();
        var repository = new MedicalRecordRepository(context);
        
        var doctor = _autoFixture.Build<Doctor>().Without(d => d.MedicalRecords).Create();
        var patient = _autoFixture.Build<Patient>()
            .With(p => p.BloodType, "A+")
            .With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-20))
            .Without(p => p.MedicalRecords).Create();
            
        context.Doctors.Add(doctor);
        context.Patients.Add(patient);
        await context.SaveChangesAsync();
        
        var record1 = new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow.AddDays(2) };
        var record2 = new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow.AddDays(1) };
        var record3 = new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow.AddDays(3) };
        
        context.MedicalRecords.AddRange(record1, record2, record3);
        await context.SaveChangesAsync();

        // Act
        var orderedRecords = await repository.GetByPatientIdAsync(patient.Id);


        // Assert
        orderedRecords.Count.ShouldBe(3);
        orderedRecords[0].Id.ShouldBe(record2.Id);
        orderedRecords[1].Id.ShouldBe(record1.Id);
        orderedRecords[2].Id.ShouldBe(record3.Id);
    }


    [Fact]
    public async Task GetDoctorPatients_ReturnsDistinctPatients()
    {
        using var context = _fixture.CreateDbContext();
        var repository = new DoctorRepository(context);
        
        var doctor = _autoFixture.Build<Doctor>().Without(d => d.MedicalRecords).Create();
        var patient1 = _autoFixture.Build<Patient>().With(p => p.BloodType, "A+").With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-20)).Without(p => p.MedicalRecords).Create();
        var patient2 = _autoFixture.Build<Patient>().With(p => p.BloodType, "B+").With(p => p.DateOfBirth, DateTime.UtcNow.AddYears(-20)).Without(p => p.MedicalRecords).Create();
            
        context.Doctors.Add(doctor);
        context.Patients.AddRange(patient1, patient2);
        await context.SaveChangesAsync();
        
        // Patient 1 visits twice, Patient 2 visits once
        context.MedicalRecords.Add(new MedicalRecord { PatientId = patient1.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow });
        context.MedicalRecords.Add(new MedicalRecord { PatientId = patient1.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow.AddDays(1) });
        context.MedicalRecords.Add(new MedicalRecord { PatientId = patient2.Id, DoctorId = doctor.Id, VisitDate = DateTime.UtcNow });
        await context.SaveChangesAsync();

        // Act
        var patients = await repository.GetDoctorPatientsAsync(doctor.Id);

        // Assert
        patients.Count.ShouldBe(2); // Should be distinct
    }

}
