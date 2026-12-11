using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Application.Interfaces;
using TestingPlatform.Requests.Answer;

namespace TestingPlatform.Controllers;

//TODO: практика, реализован контроллер ответов (репозиторий был создан ранее)
[ApiController]
[Route("api/[controller]")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
[Authorize(Roles = "Manager")]
public class AnswerController(IAnswerRepository answerRepository, IMapper mapper) : ControllerBase
{
    /// <summary>
    /// Создать ответ на вопрос
    /// </summary>
    /// <param name="answer">Модель создания ответа</param>
    /// <returns></returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    // [Authorize(Roles = "Manager")]
    public async Task<IActionResult> CreateAnswer(CreateAnswerRequest answer)
    {
        var answerId = await answerRepository.CreateAsync(mapper.Map<AnswerDto>(answer));

        return StatusCode(StatusCodes.Status201Created, new { Id = answerId });
    }

    /// <summary>
    /// Обновить ответ на вопрос
    /// </summary>
    /// <param name="answer">Модель обновления ответа</param>
    /// <returns></returns>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAnswer(UpdateAnswerRequest answer)
    {
        await answerRepository.UpdateAsync(mapper.Map<AnswerDto>(answer));

        return NoContent();
    }

    /// <summary>
    /// Удалить ответ на вопрос
    /// </summary>
    /// <param name="id">Идентификатор ответа.</param>
    /// <returns></returns>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> DeleteAnswer(int id)
    {
        await answerRepository.DeleteAsync(id);

        return NoContent();
    }
}
