# AI Personality Mod - Project Context

## 🚨 CRITICAL WORKFLOW: Use Gemini First for Token Conservation

**PURPOSE:** Minimize Claude Pro token usage (5-hour rolling window limit) by delegating most work to Gemini CLI.

**GEMINI-FIRST POLICY:**
- **ALWAYS use Gemini CLI for:** Coding, writing code, fixing errors, debugging, file modifications, creating new files, refactoring, **web searches**
- **USE GEMINI COMMAND:** `gemini -y "your detailed prompt here"` (YOLO mode auto-approves tools)
- **Gemini CLI Location:** `/home/justin/.nvm/versions/node/v20.19.5/bin/gemini` (version 0.14.0)
- **Already authenticated:** Linked to Google account, cached credentials work

**WORKFLOW:**

1. **When user requests coding/writing/debugging:**

   **Phase 1 - Exploration & Planning (Claude):**
   - Read files to understand current state (Read, Grep, Glob tools)
   - Explore codebase architecture and patterns
   - Identify what needs to change and why
   - Formulate a clear implementation plan
   - This phase should be QUICK (5-10 file reads max, not extensive analysis)

   **Phase 2 - Execution (Gemini):**
   - **Once you know WHAT to do, IMMEDIATELY delegate to Gemini** - no exceptions
   - Format: `gemini -y "Detailed instruction about what to do, including file paths, requirements, context"`
   - Include all context from exploration phase in the prompt
   - Wait for Gemini to complete the task
   - Report results back to user

   **Critical Delegation Rule:**
   - **The moment you would use Edit, Write, or NotebookEdit → delegate to Gemini instead**
   - Don't write code yourself "just this once" or "because it's quick"
   - Don't make file modifications directly unless Gemini is unavailable
   - **ONLY exception:** User explicitly says "Claude, do this yourself" or similar

2. **When Gemini hits rate limit:**
   - Gemini will return an error message about quota/rate limiting
   - Inform user: "Gemini has hit its rate limit. Taking over with Claude now."
   - Complete the task yourself using normal Claude Code tools

3. **When to use Claude directly (skip Gemini entirely):**
   - **Pure exploration/research tasks** - "How does X work?", "Find files that do Y"
   - **Planning and architecture discussions** - "What's the best approach?"
   - **Answering questions about code** - No modifications needed
   - **Bug diagnosis** - Reading/understanding errors before deciding on fix
   - User explicitly says "Claude, do this yourself" or similar

   **Note:** These are tasks with NO file modifications and NO web searches. If the task ends with "...and then fix it" or "...and implement X", you still need Gemini for the execution phase. If the task requires web search, delegate to Gemini.

**WEB SEARCH DELEGATION:**
- **ALWAYS delegate web searches to Gemini** - do NOT use Claude's WebSearch tool directly
- Format: `gemini -y "search for [your query]"`
- **ONLY use Claude's WebSearch tool if:** Gemini hits rate limit OR Gemini fails after 2+ retries
- Gemini has full web access and can perform searches more efficiently

**EXAMPLE GEMINI COMMANDS:**
```bash
# Fix a bug
gemini -y "Fix the C# compilation error in /home/justin/ai-projects/AIPersonalityMod/. The SMAPI ModEntry is failing. Update the code to use the correct API version."

# Write new code
gemini -y "Add a new feature to /home/justin/ai-projects/AIPersonalityMod/ that allows users to customize NPC personalities via config file. Include JSON schema validation."

# Web search
gemini -y "Search for the latest SMAPI best practices for Stardew Valley mod development and async HTTP calls in .NET 6.0"

# Research and implement
gemini -y "Search for how to implement retry logic for HTTP clients in C#, then update the AIClient class in /home/justin/ai-projects/AIPersonalityMod/ with proper retry and timeout handling"
```

**ERROR HANDLING:**
- If Gemini returns unclear output, parse it and report findings to user
- If Gemini times out or has network issues, wait and retry - DO NOT immediately switch to Claude
- If Gemini fails for technical reasons (not rate limit), retry at least once before considering Claude takeover
- Only switch to Claude direct if: (1) Gemini hits rate limit, OR (2) Gemini fails repeatedly after 2+ retries
- If user is dissatisfied with Gemini's work, Claude can review and improve
- **CRITICAL:** Network issues, VPN problems, or timeouts are NOT reasons to stop using Gemini - these are temporary

**TOKEN CONSERVATION GOAL:**
- Use Claude for high-level orchestration, planning, and decision-making
- Use Gemini for execution-heavy tasks (coding, debugging, file operations, web searches)
- This maximizes the value of Claude Pro's 5-hour window by focusing on strategic thinking

---

## Project Overview

This is a C# SMAPI mod for Stardew Valley that integrates with a local LLM server to provide dynamic, AI-generated NPC personalities and dialogue. The mod communicates with the Python FastAPI server to generate context-aware conversations in real-time.

## Overarching Business Goal

**Mission:** Establish a business focused on AI integration services with two core competencies:

1. **Building Quality Augmentation through AI**
   - Enhance existing products, systems, and workflows with AI capabilities
   - Focus on practical, measurable improvements to quality and efficiency
   - Leverage AI for error detection, consistency checking, and intelligent automation

2. **AI Infrastructure Integration (Local LLMs)**
   - Specialize in deploying and integrating local/on-premises LLM solutions
   - Provide privacy-focused AI that runs on client infrastructure
   - Minimize cloud dependencies and recurring API costs
   - Enable offline-capable, secure AI integrations

**Strategic Alignment:**
This mod demonstrates seamless integration of local LLM capabilities into existing software (C# game modding). It showcases real-time AI integration, client-server architecture, and quality enhancement through dynamic content generation. This serves as a proof-of-concept for integrating AI into existing applications without requiring cloud services.

## Project-Specific Value Proposition

- **Client-Side Integration:** Shows how to integrate AI into existing C# applications
- **Real-Time Processing:** Low-latency dialogue generation suitable for interactive use
- **Local-First Architecture:** All AI processing happens on-premises via Ollama
- **Quality Enhancement:** Transforms static game NPCs into dynamic, contextually-aware characters
- **User Privacy:** No data sent to external cloud services
- **Modular Design:** Clean separation between game logic and AI service

## Technical Highlights

- **Language:** C# with .NET 6.0
- **Framework:** SMAPI (Stardew Modding API)
- **Integration:** HTTP client for FastAPI communication
- **Features:**
  - Context-aware dialogue generation
  - User-specific conversation memory
  - Fallback responses when AI unavailable
  - Configurable activation key
  - Multi-user support with unique IDs

## Business Relevance

This project demonstrates the ability to:
- Integrate AI into existing C# codebases
- Build resilient systems with graceful degradation
- Create client-server AI architectures
- Enhance user experience through AI-generated content
- Deploy local LLMs for real-time applications
