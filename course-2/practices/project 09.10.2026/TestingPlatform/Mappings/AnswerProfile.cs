using AutoMapper;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Requests.Answer;
using TestingPlatform.Responses.Answer;
using TestingPlatform.Domain.Models;

namespace TestingPlatform.Infrastructure.Mappings;

public class AnswerProfile : Profile
{
    public AnswerProfile()
    {
        CreateMap<Answer, AnswerDto>().ReverseMap();

        CreateMap<CreateAnswerRequest, AnswerDto>();

        CreateMap<AnswerDto, AnswerResponse>();
    }
}
