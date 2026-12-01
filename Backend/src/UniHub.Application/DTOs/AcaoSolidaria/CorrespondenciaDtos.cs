using System.ComponentModel.DataAnnotations;
using UniHub.Domain.Entities;

namespace UniHub.Application.DTOs.AcaoSolidaria;

public class AceitarSolicitacaoDto
{
    [Required(ErrorMessage = "O ID da solicitação é obrigatório.")]
    public Guid SolicitacaoId { get; set; }
}

// DescricaoSolicitacao é o texto do pedido (NÃO é identidade) — o voluntário já
// a vê nas sugestões antes de aceitar; mostrá-la aqui dá contexto, sem vazar nada novo.
// NomeSolicitante/ContatoSolicitante só vêm preenchidos quando IdentidadeRevelada
// for true (até lá, null) — o solicitante autorizou a revelação a este voluntário.
// Mesma regra de privacy-by-design da visão espelhada (MinhaCorrespondenciaDto).
public record CorrespondenciaRespostaDto(
    Guid Id,
    string CodigoPublicoSolicitacao,
    CategoriaApoio CategoriaSolicitacao,
    string DescricaoSolicitacao,
    StatusCorrespondencia Status,
    DateTime CreatedAt,
    DateTime? AceitaEm,
    bool IdentidadeRevelada,
    string? NomeSolicitante,
    string? ContatoSolicitante);


// Visão do SOLICITANTE sobre uma correspondência das suas solicitações.
// Mostra o voluntário que aceitou pelo código público (pseudônimo). Nome e
// contato do voluntário só são preenchidos quando a identidade já foi revelada
// (até lá vêm null), espelhando o privacy-by-design do módulo.
public record MinhaCorrespondenciaDto(
    Guid Id,
    Guid SolicitacaoId,
    string CodigoPublicoSolicitacao,
    CategoriaApoio CategoriaSolicitacao,
    StatusCorrespondencia Status,
    bool IdentidadeRevelada,
    DateTime CreatedAt,
    DateTime? AceitaEm,
    string CodigoPublicoVoluntario,
    string? NomeVoluntario,
    string? ContatoVoluntario);
