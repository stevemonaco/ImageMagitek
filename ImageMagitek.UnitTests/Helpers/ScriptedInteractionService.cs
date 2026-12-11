using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TileShop.Shared.Interactions;

namespace ImageMagitek.UnitTests;

/// <summary>
/// Answers prompts from <see cref="Answers"/> and records every prompt and alert; an unanswered prompt or any request throws.
/// </summary>
public sealed class ScriptedInteractionService : IInteractionService
{
    public Queue<PromptResult> Answers { get; } = new();
    public List<(PromptChoice Choices, string Heading, string Message)> Prompts { get; } = [];
    public List<(string Heading, string Message)> Alerts { get; } = [];

    public Task AlertAsync(string heading, string message)
    {
        Alerts.Add((heading, message));
        return Task.CompletedTask;
    }

    public Task<PromptResult> PromptAsync(PromptChoice choices, string heading, string message)
    {
        Prompts.Add((choices, heading, message));
        return Task.FromResult(Answers.Dequeue());
    }

    public Task<TResult?> RequestAsync<TResult>(IRequestMediator<TResult> mediator) => throw new NotSupportedException();
}
