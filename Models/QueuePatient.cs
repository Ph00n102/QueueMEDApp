using Newtonsoft.Json;

namespace QueueMEDApp.Models;

// แก้ไขใน namespace QueueSMCApp.Models;
public class QueuePatient
{
    public int Id { get; set; }
    public string? Hn { get; set; }
    public string? QueueName { get; set; }
    
    // ใช้ JsonProperty เพื่อ map ให้ถูกต้อง
    [JsonProperty("queueHx")]
    public int? queueHx { get; set; }
    
    [JsonProperty("QueueDep")]
    public int? QueueDep { get; set; }
    
    public DateTime? CreatedAt { get; set; }
    
    [JsonProperty("QueueNameDep")]
    public string? QueueNameDep { get; set; }
    
    public int? Status { get; set; }
    public int? StatusHx { get; set; }
}