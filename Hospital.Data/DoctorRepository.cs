using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Data;

public interface IDoctorRepository
{
    Task<List<Doctor>> GetAllAsync(string? specialization, bool? isAvailable);
    Task<Doctor?> GetByIdAsync(int id);
    Task AddAsync(Doctor doctor);
    Task DeleteAsync(int id);
    Task<List<Patient>> GetDoctorPatientsAsync(int doctorId);
}

public class DoctorRepository : IDoctorRepository
{
    private readonly AppDbContext _context;

    public DoctorRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Doctor>> GetAllAsync(string? specialization, bool? isAvailable)
    {
        var query = _context.Doctors.AsQueryable();
        
        if (!string.IsNullOrWhiteSpace(specialization))
            query = query.Where(d => d.Specialization.ToLower() == specialization.ToLower());
            
        if (isAvailable.HasValue)
            query = query.Where(d => d.IsAvailable == isAvailable.Value);
            
        return await query.ToListAsync();
    }

    public async Task<Doctor?> GetByIdAsync(int id)
    {
        return await _context.Doctors.FindAsync(id);
    }

    public async Task AddAsync(Doctor doctor)
    {
        // Business Rule: LicenseNumber must be unique
        var exists = await _context.Doctors.AnyAsync(d => d.LicenseNumber == doctor.LicenseNumber);
        if (exists)
            throw new ArgumentException($"Doctor with LicenseNumber '{doctor.LicenseNumber}' already exists.");

        _context.Doctors.Add(doctor);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var doctor = await _context.Doctors.FindAsync(id);
        if (doctor != null)
        {
            _context.Doctors.Remove(doctor);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<Patient>> GetDoctorPatientsAsync(int doctorId)
    {
        return await _context.MedicalRecords
            .Where(m => m.DoctorId == doctorId)
            .Select(m => m.Patient)
            .Distinct()
            .ToListAsync();
    }
}
