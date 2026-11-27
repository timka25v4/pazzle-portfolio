using AutoMapper;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Application.Requests.Attempt;
using TestingPlatform.Application.Requests.Attempt;

namespace TestingPlatform.Mappings;

public class AttemptProfile : Profile
{
    public AttemptProfile()
    {
        CreateMap<CreateAttemptRequest, AttemptDto>();
        CreateMap<UpdateAttemptRequest, AttemptDto>();
    }
}
