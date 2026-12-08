using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Agents.AI;

namespace SozinComet.Services
{
    public interface IOperatorAgentProvider
    {
        /// <summary>
        /// Creates the AI agent if it doesn't already exist, and returns it.
        /// </summary>
        /// <returns>The AI agent.</returns>
        public AIAgent GetAgent();

        /// <summary>
        /// Gets the AI operator agent.
        /// </summary>
        public AIAgent Agent { get; }

        /// <summary>
        /// Generates a single-line response to the specified prompt within a conversation.
        /// </summary>
        /// <param name="prompt">The prompt for which to generate a response.</param>
        /// <param name="userId">The identifier of the user requesting the response.</param>
        /// <param name="conversationId">The identifier of the current conversation.</param>
        /// <returns>The generated single-line response.</returns>
        public string SingleLineResponse(string prompt, string userId, string conversationId);

        /// <summary>
        /// Generates a multi-line response to a prompt within the specified conversation.
        /// </summary>
        /// <param name="prompt">The prompt to process.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <param name="conversationId">The identifier of the conversation.</param>
        /// <returns>The generated response lines.</returns>
        public IEnumerable<string> MultiLineResponse(string prompt, string userId, string conversationId);

        /// <summary>
        /// Runs the commands associated with the supplied prompt.
        /// </summary>
        /// <param name="prompt">The prompt that identifies the commands to run.</param>
        /// <param name="userId">The identifier of the user requesting the commands.</param>
        /// <param name="conversationId">The identifier of the associated conversation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the commands that were run.</returns>
        public Task<IEnumerable<string>> RunCommandsAsync(string prompt, string userId, string conversationId);
    }
}
