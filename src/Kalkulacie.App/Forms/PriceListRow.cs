namespace Kalkulacie.App.Forms;

public record PriceListRow(
    string Výrobok,
    string Typ,
    decimal Materiál,
    decimal Práca,
    decimal UVN,
    decimal Cena,
    // Rozpis Ceny II; prázdne pri kalkulácii uloženej skôr, než Cena II pribudla
    decimal? PrácaII,
    decimal? UVNII,
    decimal? Doprava,
    decimal? PlatbaVHotovosti,
    decimal? CenaII
);
