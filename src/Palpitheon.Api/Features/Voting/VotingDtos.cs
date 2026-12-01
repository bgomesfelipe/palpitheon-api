namespace Palpitheon.Api.Features.Voting;

public record VotingStatusResponse(bool VotingOpen, DateTimeOffset UpdatedAt);

public record SetVotingRequest(bool Open);
