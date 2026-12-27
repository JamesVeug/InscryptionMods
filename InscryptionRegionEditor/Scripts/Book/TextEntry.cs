using System;
using TMPro;
using UnityEngine;

namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// Typing into a piece of text on a page.
    /// </summary>
    public class TextEntry
    {
        private const string Caret = "|";
        private const float BlinkTime = 0.5f;
        private const float RepeatDelay = 0.4f;
        private const float RepeatInterval = 0.04f;

        private readonly TextMeshPro display;
        private readonly Action<string> commit;
        private readonly Action<string> changed;
        private readonly int maxLength;

        private int caret;
        private float lastChange;
        private float nextRepeat;

        public string Text { get; private set; }

        /// <param name="display">Shows the text while it is typed.</param>
        /// <param name="commit">Called with the text at Enter, or at a click somewhere else.</param>
        /// <param name="changed">Called at every change.</param>
        public TextEntry(TextMeshPro display, string text, Action<string> commit, Action<string> changed = null, int maxLength = 400)
        {
            this.display = display;
            this.commit = commit;
            this.changed = changed;
            this.maxLength = maxLength;
            Text = text ?? string.Empty;
            caret = Text.Length;
            lastChange = Time.unscaledTime;

            // An ellipsis would hide what is being typed
            display.overflowMode = TextOverflowModes.Overflow;
            display.color = PageSurface.Ink;
        }

        public void Commit() => commit(Text);

        /// <returns>False once the player is done.</returns>
        public bool Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                return false;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Commit();
                return false;
            }

            bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (control && Input.GetKeyDown(KeyCode.V))
            {
                Insert(GUIUtility.systemCopyBuffer.Replace("\r", string.Empty).Replace('\n', ' '));
            }
            else if (!control)
            {
                foreach (char character in Input.inputString)
                {
                    if (character == '\b')
                    {
                        Remove(caret - 1);
                    }
                    else if (!char.IsControl(character))
                    {
                        Insert(character.ToString());
                    }
                }
            }

            if (Pressed(KeyCode.LeftArrow)) MoveCaret(caret - 1);
            if (Pressed(KeyCode.RightArrow)) MoveCaret(caret + 1);
            if (Input.GetKeyDown(KeyCode.Home)) MoveCaret(0);
            if (Input.GetKeyDown(KeyCode.End)) MoveCaret(Text.Length);
            if (Pressed(KeyCode.Delete)) Remove(caret);

            bool showCaret = Mathf.Repeat(Time.unscaledTime - lastChange, BlinkTime * 2f) < BlinkTime;
            string shown = Text.Insert(caret, showCaret ? Caret : " ");
            if (display.text != shown)
            {
                display.text = shown;
            }
            return true;
        }

        /// <summary>
        /// For tests, and for anything else that has no keyboard.
        /// </summary>
        public void Insert(string text)
        {
            text = text.Substring(0, Mathf.Clamp(maxLength - Text.Length, 0, text.Length));
            Text = Text.Insert(caret, text);
            MoveCaret(caret + text.Length);
            changed?.Invoke(Text);
        }

        private void Remove(int index)
        {
            if (index < 0 || index >= Text.Length)
            {
                return;
            }
            Text = Text.Remove(index, 1);
            MoveCaret(index);
            changed?.Invoke(Text);
        }

        private void MoveCaret(int position)
        {
            caret = Mathf.Clamp(position, 0, Text.Length);
            lastChange = Time.unscaledTime;
        }

        private bool Pressed(KeyCode key)
        {
            if (Input.GetKeyDown(key))
            {
                nextRepeat = Time.unscaledTime + RepeatDelay;
                return true;
            }
            if (Input.GetKey(key) && Time.unscaledTime >= nextRepeat)
            {
                nextRepeat = Time.unscaledTime + RepeatInterval;
                return true;
            }
            return false;
        }
    }
}
