using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;
using AutoFixture;

namespace Hospital.Data;

public interface IDbInitializer
{
    Task SeedAsync(int count);
}

public class DbInitializer : IDbInitializer
{
    private readonly AppDbContext _context;
    private static readonly string[] ValidBloodTypes = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };

    public DbInitializer(AppDbContext context)
    {
        _context = context;
    }

    public async Task SeedAsync(int count)
    {
        // Check if data already exists to avoid duplication in non-clean environments
        if (await _context.Patients.AnyAsync()) return;

        var fixture = new Fixture();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        var random = new Random();

        // 1. Generate Doctors (~1% of total records)
        int numDoctors = Math.Max(1, count / 100);
        var doctors = fixture.Build<Doctor>()
            .With(d => d.Id, 0)
            .With(d => d.LicenseNumber, () => $"LIC-{Guid.NewGuid():N}"[..16].ToUpper())
            .With(d => d.IsAvailable, true)
            .Without(d => d.MedicalRecords)
            .CreateMany(numDoctors)
            .ToList();

        await _context.Doctors.AddRangeAsync(doctors);
        await _context.SaveChangesAsync();

        // 2. Generate Patients (~20% of total records)
        int numPatients = Math.Max(1, count / 5);
        var patients = fixture.Build<Patient>()
            .With(p => p.Id, 0)
            .With(p => p.BloodType, () => ValidBloodTypes[random.Next(ValidBloodTypes.Length)])
            .With(p => p.DateOfBirth, () => DateTime.UtcNow.AddYears(-random.Next(1, 80)).AddDays(-random.Next(0, 365)))
            .Without(p => p.MedicalRecords)
            .CreateMany(numPatients)
            .ToList();

        await _context.Patients.AddRangeAsync(patients);
        await _context.SaveChangesAsync();

        // 3. Generate Medical Records (remaining records)
        int numRecords = count - numDoctors - numPatients;
        var records = new List<MedicalRecord>();

        for (int i = 0; i < numRecords; i++)
        {
            var patient = patients[random.Next(patients.Count)];
            var doctor = doctors[random.Next(doctors.Count)];

            var visitDate = DateTime.UtcNow.AddDays(-random.Next(1, 1000));
            var record = fixture.Build<MedicalRecord>()
                .With(r => r.Id, 0)
                .With(r => r.PatientId, patient.Id)
                .With(r => r.DoctorId, doctor.Id)
                .With(r => r.VisitDate, visitDate)
                .With(r => r.FollowUpDate, visitDate.AddDays(random.Next(7, 30)))
                .Without(r => r.Patient)
                .Without(r => r.Doctor)
                .Create();

            records.Add(record);
        }

        await _context.MedicalRecords.AddRangeAsync(records);
        await _context.SaveChangesAsync();
    }
}
