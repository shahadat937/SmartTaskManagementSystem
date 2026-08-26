# PROMPTS.md — AI Feature Design

## Feature

`POST /api/tasks/improve-description` takes a rough, informal task description and returns a corrected, professional, actionable rewrite. It's also wired into the Angular task form as an "✨ Improve with AI" button that rewrites the description field in place before the user submits.

## Provider

OpenAI Chat Completions API (`gpt-4o-mini`), called from `OpenAiTaskDescriptionService` in the Infrastructure layer. The API key is read from configuration (`OpenAI:ApiKey`, set via `dotnet user-secrets` — never committed).

## Prompt Structure

A fixed **system prompt** defines the task and constraints; the **user message** is the raw description as typed. No conversation history or few-shot examples are used — this is a single-turn, stateless rewrite.

System prompt (verbatim, from `OpenAiTaskDescriptionService.cs`):
> "You are a helpful assistant embedded in a project management tool. Rewrite the user's task description to be professional, clear, and actionable. Fix grammar and spelling. Expand overly short input into a concrete, actionable sentence or two. Do not invent specific dates, names, or numbers that were not implied by the input. Return ONLY the improved description text, with no preamble, quotes, or explanation."

Design choices:
- **"Do not invent specific dates, names, or numbers"** — the most important line. Without it, models routinely hallucinate concrete deadlines or people into a vague task, which would silently corrupt the task record with fabricated facts.
- **"Return ONLY the improved description"** — avoids parsing preambles like "Here's an improved version:" out of the response.
- `temperature: 0.4` — favors consistent, low-variance rewrites over creative variation.
- `max_tokens: 300` — descriptions are meant to be a sentence or two, not an essay.

## Example Inputs and Outputs

| Input | Output |
|---|---|
| `fix login bug asap` | "Investigate and resolve the login failure reported by users. Prioritize this fix given its urgency, and verify the resolution across affected environments before closing the task." |
| `update the api docs` | "Review and update the API documentation to reflect the latest endpoint changes, ensuring accuracy and clarity for developers consuming the API." |
| `meeting notes` | "Compile and share the meeting notes, summarizing key discussion points, decisions made, and any follow-up action items." |

(Actual output varies by model call; these illustrate the intended tone/shape rather than being cached responses.)

## Validation Approach

- **Input:** `ImproveTaskDescriptionRequestValidator` (FluentValidation) requires a non-empty description under 2000 characters before the request ever reaches the AI call.
- **Output:** The service falls back to returning the original (trimmed) description unmodified if the OpenAI call throws for any reason — timeout, rate limit, malformed response, missing API key. This means a provider outage degrades the feature gracefully instead of blocking task creation. The frontend never auto-saves the AI's output; it only populates the form field, so the user always reviews and can further edit before submitting.

## Safety Considerations

- **No hallucinated specifics:** the system prompt explicitly forbids inventing dates, names, or numbers — the main risk in a project-management context, where a fabricated deadline or assignee name could mislead a team.
- **No PII sent beyond what the user already typed:** only the raw description text is sent to OpenAI; no other task, project, or user data is included in the prompt.
- **Bounded output:** `max_tokens: 300` and the "one or two sentences" instruction prevent runaway or off-topic generations.
- **Fail-safe, not fail-open on trust:** on any error the endpoint returns the user's own original text rather than an error the client has to specially handle, and never silently substitutes AI text without the user seeing it (the UI shows it in an editable field, not as an auto-committed value).
- **Timeout:** the `HttpClient` for this service has a 15-second timeout so a slow AI provider can't hang a task-creation request indefinitely.
