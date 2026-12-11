using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Application.Interfaces;
using TestingPlatform.Infrastructure.Data;
using TestingPlatform.Domain.Models;
using TestingPlatform.Infrastructure.Exceptions;
using TestingPlatform.Domain.Enums;

namespace TestingPlatform.Infrastructure.Repositories;

public class AnswerRepository : IAnswerRepository
{
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public AnswerRepository(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }
    public async Task<int> CreateAsync(AnswerDto answerDto)
    {
        var answer = _mapper.Map<Answer>(answerDto);

        var question = await _context.Questions
            .Include(question => question.Answers)
            .FirstOrDefaultAsync(question => question.Id == answerDto.QuestionId);

        if (question is null)
            throw new EntityNotFoundException("Вопрос не найден.");

        if (question.AnswerType == nameof(AnswerType.Text))
            throw new ArgumentException("К текстовому вопросу нельзя добавить ответ");

        if (question.AnswerType == nameof(AnswerType.SingleChoice) && answer.IsCorrect && question.Answers.Any(a => a.IsCorrect))
            throw new ArgumentException("В данном типе теста можно выбрать только один правильный ответ");

        var answerId = await _context.AddAsync(answer);
        await _context.SaveChangesAsync();

        return answerId.Entity.Id;
    }
    public async Task<IEnumerable<AnswerDto>> GetAllAsync()
    {
        var answers = await _context.Answers.ToListAsync();
        return _mapper.Map<IEnumerable<AnswerDto>>(answers);
    }

    public async Task<AnswerDto> GetByIdAsync(int id)
    {
        var test = await _context.Tests.FindAsync(id);
        return _mapper.Map<AnswerDto>(test);
    }

    public async Task AddAsync(AnswerDto answerDto)
    {
        var answer = _mapper.Map<Answer>(answerDto);
        await _context.Answers.AddAsync(answer);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AnswerDto answerDto)
    {
        var answer = _mapper.Map<Answer>(answerDto);
        _context.Answers.Update(answer);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int answerId)
    {
        var answer = await _context.Answers.FirstOrDefaultAsync(answer => answer.Id == answerId);

        if (answer == null)
        {
            throw new EntityNotFoundException("Ответ не найден.");
        }

        _context.Answers.Remove(answer);
        await _context.SaveChangesAsync();
    }
}
