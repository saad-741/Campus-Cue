using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CampusCue.Models.Enums;

namespace CampusCue.Models;

public class Attendance
{
    [Key]
    public int AttendanceId { get; set; }

    public int RegistrationId { get; set; }

    public AttendanceStatus Status { get; set; } = AttendanceStatus.NotMarked;

    public DateTime? MarkedAt { get; set; }

    [ForeignKey(nameof(RegistrationId))]
    public EventRegistration? Registration { get; set; }
}
