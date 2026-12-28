using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Sigils.Testing
{
    /// <summary>
    /// The sandbox for agents: starts it when needed, makes one thing happen and answers with what the sigil did.
    /// </summary>
    internal static class SandboxTool
    {
        // Loading the table and drawing the first cards takes a while
        private const float StartTimeout = 25f;

        // Long enough for a few attacks. A sigil that lets the player pick a slot waits for as long as that takes
        private const float CauseTimeout = 20f;

        public static Task<string> Run(MonoBehaviour runner, AgentArguments arguments)
        {
            if (SigilSandbox.Instance == null)
            {
                Start(arguments);
            }
            if (arguments.Has("onLeshysSide"))
            {
                SigilSandbox.Instance.OnLeshysSide = arguments.Flag("onLeshysSide");
            }

            TaskCompletionSource<string> done = new TaskCompletionSource<string>();
            runner.StartCoroutine(Run(SigilSandbox.Instance, arguments.Has("cause") ? arguments.Text("cause") : null, done));
            return done.Task;
        }

        private static void Start(AgentArguments arguments)
        {
            if (TestBench.Playing)
            {
                throw new InvalidOperationException("A test battle is being played. editor_test_stop ends it");
            }
            if (!EditorSession.Active || EditorController.Instance?.Ready != true || !(EditorSession.Current is SigilEditor editor))
            {
                throw new InvalidOperationException("The sandbox is for sigils. Open one with editor_load or editor_new first");
            }

            SigilDocument document = (SigilDocument)editor.Document;
            if (arguments.Has("card"))
            {
                document.SetTestCard(FindCard(arguments.Text("card")));
            }
            if (arguments.Has("other"))
            {
                document.OtherCard = FindCard(arguments.Text("other"));
            }
            editor.StartSandbox();
        }

        private static string FindCard(string name) => GameLists.GetCards().Exists(a => a.Id == name) ? name : throw new ArgumentException($"There is no card {name}. editor_list cards has the names");

        private static IEnumerator Run(SigilSandbox sandbox, string cause, TaskCompletionSource<string> done)
        {
            float end = Time.realtimeSinceStartup + StartTimeout;
            while (sandbox != null && !sandbox.Ready && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            int since = sandbox == null ? 0 : sandbox.LineCount;
            if (sandbox != null && sandbox.Ready && cause != null)
            {
                try
                {
                    sandbox.Run(cause);
                }
                catch (Exception e)
                {
                    done.SetException(e);
                    yield break;
                }
                end = Time.realtimeSinceStartup + CauseTimeout;
                while (sandbox != null && sandbox.Busy && Time.realtimeSinceStartup < end)
                {
                    yield return null;
                }
            }

            if (sandbox == null)
            {
                done.SetException(new InvalidOperationException("The sandbox has ended"));
                yield break;
            }
            Dictionary<string, object> answer = sandbox.Describe();
            answer["log"] = sandbox.GetLines(since);
            done.SetResult(AgentJson.Write(answer));
        }
    }
}
