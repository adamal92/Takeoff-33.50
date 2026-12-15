using SozinComet.Models;

namespace SozinComet.Services;

public sealed class AgenticTeamPolicy : IAgenticTeamPolicy
{
    private readonly int maxObjectiveLength;

    public AgenticTeamPolicy(AgentTeamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);
        maxObjectiveLength = options.MaxObjectiveLength;
    }

    public void ValidateRequest(AgentTeamRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RequestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.CallerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ConversationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Objective);

        if (request.Objective.Length > maxObjectiveLength)
        {
            throw new ArgumentException(
                $"The objective cannot exceed {maxObjectiveLength} characters.",
                nameof(request));
        }
    }

    public void ValidateOptions(AgentTeamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Roles is null || options.Roles.Count == 0)
        {
            throw new ArgumentException("At least one agent role must be configured.", nameof(options));
        }

        if (options.MaxRoleCount <= 0
            || options.MaxObjectiveLength <= 0
            || options.MaxRoleOutputLength <= 0
            || options.MaxRoleInstructionLength <= 0)
        {
            throw new ArgumentException("All team limits must be greater than zero.", nameof(options));
        }

        if (options.Roles.Count > options.MaxRoleCount)
        {
            throw new ArgumentException(
                $"The team cannot contain more than {options.MaxRoleCount} roles.",
                nameof(options));
        }

        var roleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in options.Roles)
        {
            if (role is null)
            {
                throw new ArgumentException("A configured role cannot be null.", nameof(options));
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(role.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(role.Instructions);
            if (role.Rank < 0)
            {
                throw new ArgumentException("A role rank cannot be negative.", nameof(options));
            }

            if (role.Id.Length > 100)
            {
                throw new ArgumentException("A role ID cannot exceed 100 characters.", nameof(options));
            }

            if (role.Instructions.Length > options.MaxRoleInstructionLength)
            {
                throw new ArgumentException(
                    $"Role instructions cannot exceed {options.MaxRoleInstructionLength} characters.",
                    nameof(options));
            }

            if (!roleIds.Add(role.Id))
            {
                throw new ArgumentException($"Role ID '{role.Id}' is duplicated.", nameof(options));
            }
        }
    }
}
