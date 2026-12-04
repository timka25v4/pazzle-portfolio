using System.ComponentModel.DataAnnotations;

namespace TestingPlatform.Requests.Test;

public class UpdateTestRequest : CreateTestRequest
{
    [Required]
    public int Id { get; set; }
}
