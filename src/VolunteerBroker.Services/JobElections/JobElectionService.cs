using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.JobElections;

public sealed class JobElectionService(
    IVolunteerRepository volunteerRepository,
    IJobRepository jobRepository,
    IJobCommitmentRepository commitmentRepository) : IJobElectionService
{
    public async Task<JobCommitment> ElectAsync(Guid volunteerId, Guid jobId, CreateJobElectionInput input, CancellationToken cancellationToken = default)
    {
        _ = await volunteerRepository.GetByIdAsync(volunteerId, cancellationToken)
            ?? throw new InvalidOperationException("Volunteer was not found.");

        var job = await jobRepository.GetByIdAsync(jobId, cancellationToken)
            ?? throw new InvalidOperationException("Job was not found.");

        if (!string.Equals(job.Status, "Open", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only open jobs can be elected.");
        }

        var existing = await commitmentRepository.GetByJobAndVolunteerAsync(jobId, volunteerId, cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException("Volunteer has already elected this job.");
        }

        var electionType = string.IsNullOrWhiteSpace(input.ElectionType) ? string.Empty : input.ElectionType.Trim();
        if (!string.Equals(electionType, "Whole", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(electionType, "Partial", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Election type must be Whole or Partial.");
        }

        var normalizedType = string.Equals(electionType, "Whole", StringComparison.OrdinalIgnoreCase)
            ? "Whole"
            : "Partial";

        if (normalizedType == "Partial")
        {
            var hasHours = input.CommittedHoursPerWeek.HasValue && input.CommittedHoursPerWeek.Value > 0;
            var hasScope = !string.IsNullOrWhiteSpace(input.CommittedTaskScope);
            if (!hasHours && !hasScope)
            {
                throw new InvalidOperationException("Partial elections must include hours or task scope.");
            }
        }

        var commitment = new JobCommitment
        {
            Id = Guid.NewGuid(),
            JobId = jobId,
            VolunteerId = volunteerId,
            ElectionType = normalizedType,
            CommittedHoursPerWeek = normalizedType == "Whole" ? null : input.CommittedHoursPerWeek,
            CommittedTaskScope = normalizedType == "Whole" ? null : input.CommittedTaskScope?.Trim(),
            Status = "Active",
            CreatedUtc = DateTime.UtcNow,
        };

        await commitmentRepository.CreateAsync(commitment, cancellationToken);
        return commitment;
    }

    public async Task<IReadOnlyList<VolunteerCompletedJobSummary>> ListCompletedJobsAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var commitments = await commitmentRepository.ListByVolunteerAsync(volunteerId, cancellationToken);
        var completed = commitments
            .Where(x => string.Equals(x.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.CreatedUtc)
            .ToArray();

        var results = new List<VolunteerCompletedJobSummary>(completed.Length);
        foreach (var commitment in completed)
        {
            var job = await jobRepository.GetByIdAsync(commitment.JobId, cancellationToken);
            if (job is null)
            {
                continue;
            }

            results.Add(new VolunteerCompletedJobSummary
            {
                JobId = job.Id,
                Title = job.Title,
                RequestorName = job.RequestorName,
                ElectionType = commitment.ElectionType,
                CommittedHoursPerWeek = commitment.CommittedHoursPerWeek,
                CommittedTaskScope = commitment.CommittedTaskScope,
                CompletedUtc = commitment.CreatedUtc,
            });
        }

        return results;
    }
}
