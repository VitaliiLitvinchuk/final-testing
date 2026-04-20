namespace Hospital.Data.Models;

public class MedicalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string Treatment { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime VisitDate { get; set; }
    public DateTime? FollowUpDate { get; set; }
    
    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }

}
