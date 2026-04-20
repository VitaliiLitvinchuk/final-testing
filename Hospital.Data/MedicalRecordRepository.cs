using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Data;

public interface IMedicalRecordRepository
{
    Task AddAsync(MedicalRecord record);
    Task<List<MedicalRecord>> GetByPatientIdAsync(int patientId);
}

public class MedicalRecordRepository : IMedicalRecordRepository
{
    private readonly AppDbContext _context;

    public MedicalRecordRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(MedicalRecord record)
    {
        // Business Rule: FollowUpDate must be after VisitDate
        if (record.FollowUpDate.HasValue && record.FollowUpDate.Value <= record.VisitDate)
            throw new ArgumentException("FollowUpDate must be after VisitDate.");

        // NEW FLOW: Verify patient and doctor exist
        var patientExists = await _context.Patients.AnyAsync(p => p.Id == record.PatientId);
        if (!patientExists)
            throw new ArgumentException("Patient not found.");

        var doctorExists = await _context.Doctors.AsNoTracking().AnyAsync(d => d.Id == record.DoctorId);
        if (!doctorExists)
            throw new ArgumentException("Doctor not found.");

        _context.MedicalRecords.Add(record);
        await _context.SaveChangesAsync();
    }

    public async Task<List<MedicalRecord>> GetByPatientIdAsync(int patientId)
    {
        return await _context.MedicalRecords
            .Where(m => m.PatientId == patientId)
            .OrderBy(m => m.VisitDate)
            .ToListAsync();
    }
}
