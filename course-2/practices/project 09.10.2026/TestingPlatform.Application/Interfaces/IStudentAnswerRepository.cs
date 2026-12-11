using TestingPlatform.Application.Dtos;

namespace TestingPlatform.Application.Interfaces;

//TODO: практика, добавляем интерфейс репозитория ответа студента
public interface IStudentAnswerRepository
{
    /// <summary>
    /// Добавить ответ на вопрос
    /// </summary>
    /// <param name="userAttemptAnswerDto">Модель ответа на вопрос</param>
    /// <returns></returns>
    Task CreateAsync(UserAttemptAnswerDto userAttemptAnswerDto);
}
