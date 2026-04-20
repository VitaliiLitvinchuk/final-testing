using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorRepository _repository;

    public DoctorsController(IDoctorRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<List<Doctor>>> GetAll([FromQuery] string? specialization, [FromQuery] bool? isAvailable)
    {
        var doctors = await _repository.GetAllAsync(specialization, isAvailable);
        return Ok(doctors);
    }

    [HttpPost]
    public async Task<ActionResult<Doctor>> Create([FromBody] Doctor doctor)
    {
        try
        {
            await _repository.AddAsync(doctor);
            return CreatedAtAction(nameof(GetAll), new { id = doctor.Id }, doctor);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id}/patients")]
    public async Task<ActionResult<List<Patient>>> GetPatients(int id)
    {
        var patients = await _repository.GetDoctorPatientsAsync(id);
        return Ok(patients);
    }

}
