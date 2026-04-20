using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PatientsController : ControllerBase
{
    private readonly IPatientRepository _patientRepository;
    private readonly IMedicalRecordRepository _recordRepository;

    public PatientsController(IPatientRepository patientRepository, IMedicalRecordRepository recordRepository)
    {
        _patientRepository = patientRepository;
        _recordRepository = recordRepository;
    }

    [HttpGet]
    public async Task<ActionResult<List<Patient>>> GetAll()
    {
        var patients = await _patientRepository.GetAllAsync();
        return Ok(patients);
    }

    [HttpGet("filter")]
    public async Task<ActionResult<List<Patient>>> Filter([FromQuery] string name)
    {
        var patients = await _patientRepository.SearchAsync(name);
        return Ok(patients);
    }


    [HttpGet("{id}")]
    public async Task<ActionResult<Patient>> GetById(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);
        if (patient == null)
            return NotFound();
        return Ok(patient);
    }

    [HttpPost]
    public async Task<ActionResult<Patient>> Create([FromBody] Patient patient)
    {
        try
        {
            await _patientRepository.AddAsync(patient);
            return CreatedAtAction(nameof(GetById), new { id = patient.Id }, patient);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id}/records")]
    public async Task<ActionResult<List<MedicalRecord>>> GetRecords(int id)
    {
        var patient = await _patientRepository.GetByIdAsync(id);
        if (patient == null)
            return NotFound();

        var records = await _recordRepository.GetByPatientIdAsync(id);
        return Ok(records);
    }

}
