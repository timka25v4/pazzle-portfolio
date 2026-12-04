using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Application.Interfaces;
using TestingPlatform.Requests.Test;
using TestingPlatform.Responses.Test;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TestingPlatform.Responses.Test;
using TestingPlatform.Requests.Test;

namespace TestingPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TestsController(ITestRepository testRepository, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAllTests(
        [FromQuery] bool? isPublic,
        [FromQuery] List<int> groupIds,
        [FromQuery] List<int> studentIds)
    {
        var tests = await testRepository.GetAllAsync(isPublic, groupIds, studentIds);
        return Ok(mapper.Map<IEnumerable<TestResponse>>(tests));
    }

    [HttpGet("student/{studentId:int}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetAllForStudent(int studentId)
    {
        var tests = await testRepository.GetAllForStudent(studentId);
        return Ok(mapper.Map<IEnumerable<TestResponse>>(tests));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTestById(int id)
    {
        var test = await testRepository.GetByIdAsync(id);
        return Ok(mapper.Map<TestResponse>(test));
    }

    [HttpGet("recent")]
    public async Task<IActionResult> GetTopRecent([FromQuery] int count = 5)
    {
        var tests = await testRepository.GetTopRecentAsync(count);
        return Ok(mapper.Map<IEnumerable<TestResponse>>(tests));
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> CreateTest([FromBody] CreateTestRequest test)
    {
        var id = await testRepository.CreateAsync(mapper.Map<TestDto>(test));
        return StatusCode(StatusCodes.Status201Created, new { Id = id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> UpdateTest(int id, [FromBody] UpdateTestRequest test)
    {
        if (id != test.Id)
            return BadRequest("Id в маршруте и теле запроса не совпадают.");

        await testRepository.UpdateAsync(mapper.Map<TestDto>(test));
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> DeleteTest(int id)
    {
        await testRepository.DeleteAsync(id);
        return NoContent();
    }

    // Эндпоинты аналитики (из Уровня 2 репозитория)
    [HttpGet("stats/by-type")]
    public async Task<IActionResult> GetTestCountByType()
        => Ok(await testRepository.GetTestCountByTypeAsync());

    [HttpGet("stats/courses")]
    public async Task<IActionResult> GetCourseStats()
        => Ok(await testRepository.GetCourseStatsAsync());

    [HttpGet("stats/directions")]
    public async Task<IActionResult> GetDirectionAverages()
        => Ok(await testRepository.GetDirectionAveragesAsync());

    [HttpGet("stats/timeline")]
    public async Task<IActionResult> GetTestTimelineByPublic()
        => Ok(await testRepository.GetTestTimelineByPublicAsync());

    [HttpGet("stats/top-groups")]
    public async Task<IActionResult> GetTopGroupsByTestCount([FromQuery] int top = 10)
        => Ok(await testRepository.GetTopGroupsByTestCountAsync(top));

    [HttpGet("manage")]
    [Authorize(Roles = "Manager")]
    [ProducesResponseType(typeof(IEnumerable<TestResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTestsForManager([FromQuery] bool? isPublic, [FromQuery] List<int> groupIds, [FromQuery] List<int> studentIds)
    {
        var userId = HttpContext.User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        var tests = await testRepository.GetAllAsync(isPublic, groupIds, studentIds);

        return Ok(mapper.Map<IEnumerable<TestResponse>>(tests));
    }

}
