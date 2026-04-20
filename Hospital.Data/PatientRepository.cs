using Hospital.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Data;

public interface IPatientRepository
{
    Task<List<Patient>> GetAllAsync();
    Task<Patient?> GetByIdAsync(int id);
    Task AddAsync(Patient patient);
    Task DeleteAsync(int id);
    Task<List<Patient>> SearchAsync(string name);
}

public class PatientRepository : IPatientRepository
{
    private readonly AppDbContext _context;
    private static readonly HashSet<string> ValidBloodTypes = new(StringComparer.OrdinalIgnoreCase) 
    { 
        "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" 
    };

    public PatientRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Patient>> GetAllAsync()
    {
        return await _context.Patients.ToListAsync();
    }

    public async Task<Patient?> GetByIdAsync(int id)
    {
        return await _context.Patients
            .Include(p => p.MedicalRecords)
            .ThenInclude(m => m.Doctor)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(Patient patient)
    {
        if (patient.DateOfBirth > DateTime.UtcNow)
            throw new ArgumentException("DateOfBirth cannot be in the future.");

        if (!ValidBloodTypes.Contains(patient.BloodType))
            throw new ArgumentException($"Invalid BloodType. Must be one of: {string.Join(", ", ValidBloodTypes)}");

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient != null)
        {
            _context.Patients.Remove(patient);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<Patient>> SearchAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return await GetAllAsync();

        var pattern = $"%{name}%";
        return await _context.Patients
            .Where(p => EF.Functions.ILike(p.FirstName, pattern) || EF.Functions.ILike(p.LastName, pattern))
            .ToListAsync();
    }
}
