using System.ComponentModel.DataAnnotations;

namespace TestingPlatform.Application.Requests.Test;

public class UpdateTestRequest : CreateTestRequest
{
    [Required]
    public int Id { get; set; }
}
