using SeiveIT.Entities;
using SeiveIT.Utilities;

namespace SeiveIT.Services.Export
{
    public record OutcropReport(Outcrop Outcrop, SieveResult? Result, string? Problem);

    public record Report(Project? Project, IReadOnlyList<OutcropReport> Outcrops, bool IsWholeProject);
}
