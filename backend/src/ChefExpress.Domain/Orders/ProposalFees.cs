namespace ChefExpress.Domain.Orders;

/// <summary>
/// Fees worked out when the proposal is sent, and the rule used (README, "Taxa de serviço").
/// Kept in the proposal so a later change in the configuration does not change proposals already sent.
/// The calculation itself is task 13.
/// </summary>
public sealed record ProposalFees(
    decimal ClientFee,
    decimal ProfessionalFee,
    decimal ClientFeePercent,
    decimal ClientFeeMinimum,
    decimal ProfessionalFeePercent,
    decimal ProfessionalFeeMinimum);
