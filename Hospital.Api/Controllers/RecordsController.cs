using Hospital.Data;
using Hospital.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecordsController : ControllerBase
{
    private readonly IMedicalRecordRepository _repository;

    public RecordsController(IMedicalRecordRepository repository)
    {
        _repository = repository;
    }

    [HttpPost]
    public async Task<ActionResult<MedicalRecord>> Create([FromBody] MedicalRecord record)
    {
        try
        {
            await _repository.AddAsync(record);
            return Created(string.Empty, record);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

}
