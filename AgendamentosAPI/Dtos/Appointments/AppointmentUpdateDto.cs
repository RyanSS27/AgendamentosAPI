using System.ComponentModel.DataAnnotations;

namespace AgendamentosAPI.Dtos.Appointments;

public record AppointmentUpdateDto(
    [Required(ErrorMessage = "Forneça um título descritivo para o agendamento (ex: 'Consulta de Rotina').")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O título deve conter entre 3 e 100 caracteres.")]
    string Title,

    [StringLength(500, ErrorMessage = "O texto das observações excedeu o limite máximo de 500 caracteres.")]
    string? Observations = null
);