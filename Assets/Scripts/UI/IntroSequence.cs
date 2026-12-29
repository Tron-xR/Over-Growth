using System.Collections;
using Game.Core;
using Game.Dialogue;
using Game.Player;
using UnityEngine;

namespace Game.UI
{
    public class IntroSequence : MonoBehaviour
    {
        const string IntroDoneFlag = "intro.done";
        const string ControlLock = "ui.intro_sequence";

        [SerializeField] CanvasGroup blackScreen;
        [SerializeField] PlayerController player;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField] DialogueLine[] lines;
        Coroutine intro;
        bool ownsControlLock;

        void Start()
        {
            if (blackScreen == null || player == null || dialogueRunner == null || !dialogueRunner.HasLineListener || !HasValidLines())
            {
                Debug.LogError("IntroSequence requires a black screen, PlayerController, four valid lines, DialogueRunner, and enabled DialogueBox listener.", this);
                enabled = false;
                return;
            }

            player.AddLock(ControlLock);
            ownsControlLock = true;
            blackScreen.alpha = 1f;
            blackScreen.blocksRaycasts = true;
            intro = StartCoroutine(BeginIntro());
        }

        void OnDisable()
        {
            if (intro != null) StopCoroutine(intro);
            intro = null;
            ReleaseControlLock();
            if (blackScreen != null)
            {
                blackScreen.alpha = 0f;
                blackScreen.blocksRaycasts = false;
            }
        }

        bool HasValidLines()
        {
            if (lines == null || lines.Length != 4) return false;
            foreach (var line in lines)
                if (line == null || string.IsNullOrWhiteSpace(line.id) || string.IsNullOrWhiteSpace(line.text)) return false;
            return true;
        }

        IEnumerator BeginIntro()
        {
            try
            {
                // Let SaveCoordinator restore flags from disk before checking the intro gate.
                yield return null;
                if (!DialogueSequence.CanStartIntro(GameState.Has(IntroDoneFlag))) yield break;

                yield return dialogueRunner.Play(new DialogueSequence(lines));
                if (!dialogueRunner.LastPlaySucceeded)
                {
                    Debug.LogError("Intro dialogue did not complete; the intro can be retried when the sequence is enabled again.", this);
                    yield break;
                }

                GameState.Set(IntroDoneFlag);
            }
            finally
            {
                if (blackScreen != null)
                {
                    blackScreen.alpha = 0f;
                    blackScreen.blocksRaycasts = false;
                }
                ReleaseControlLock();
                intro = null;
            }
        }

        void ReleaseControlLock()
        {
            if (!ownsControlLock) return;
            player?.RemoveLock(ControlLock);
            ownsControlLock = false;
        }
    }
}
