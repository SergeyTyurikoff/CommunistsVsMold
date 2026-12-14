using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kommunisty.Games1
{
    [Serializable]
    public sealed class CampaignData
    {
        public SceneData[] scenes;
    }

    [Serializable]
    public sealed class SceneData
    {
        public string id, chapter, text, shot;
        public string[] events, assets;
    }

    public enum CampaignForm
    {
        Normal,
        Involuntary,
        Permanent
    }

    public sealed class CampaignFlow
    {
        private static readonly int[] ChapterLengths = { 12, 9, 14, 7, 5, 9, 8, 4, 5, 16, 7, 9 };

        private static readonly Dictionary<string, string[]> ExpectedEvents = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "01.06", new[] { "give:obrez" } },
            { "02.01", new[] { "thirst_on" } },
            { "02.02", new[] { "learn:move", "give:water" } },
            { "02.06", new[] { "give:pistol" } },
            { "03.04", new[] { "give:mosin" } },
            { "03.06", new[] { "give:green" } },
            { "03.08", new[] { "cure", "learn:turbo" } },
            { "04.07", new[] { "give:tablet" } },
            { "05.02", new[] { "learn:bounce" } },
            { "06.01", new[] { "give:maxim" } },
            { "06.06", new[] { "confiscate" } },
            { "07.03", new[] { "use_tablet" } },
            { "07.08", new[] { "restore", "give:conductor" } },
            { "08.02", new[] { "give:gas" } },
            { "10.10", new[] { "involuntary" } },
            { "10.12", new[] { "face_return" } },
                { "10.16", new[] { "permanent" } },
            { "11.01", new[] { "chariot" } },
            { "11.07", new[] { "dismount" } },
            { "12.08", new[] { "blackout" } }
        };

        private readonly SceneData[] scenes;
        private readonly string[][] sceneEvents;
        private readonly Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> items = new List<string>();
        private readonly List<string> skills = new List<string>();
        private readonly List<string> confiscatedItems = new List<string>();
        private readonly int introChoiceIndex;
        private readonly int sleepEndingIndex;

        public CampaignFlow(CampaignData data)
        {
            if (data == null || data.scenes == null)
                throw new ArgumentException("Campaign scenes are required.", nameof(data));

            scenes = (SceneData[])data.scenes.Clone();
            sceneEvents = new string[scenes.Length][];
            int index = 0;
            for (int chapter = 1; chapter <= ChapterLengths.Length; chapter++)
            {
                for (int line = 1; line <= ChapterLengths[chapter - 1]; line++)
                {
                    string id = string.Format(CultureInfo.InvariantCulture, "{0:00}.{1:00}", chapter, line);
                    if (id == "01.12" || id == "12.09")
                        continue;

                    if (index >= scenes.Length || scenes[index] == null || scenes[index].id != id)
                        throw new ArgumentException($"Expected scene {id} at index {index}.", nameof(data));

                    if (!ExpectedEvents.TryGetValue(id, out string[] expected))
                        expected = Array.Empty<string>();

                    string[] actual = scenes[index].events ?? Array.Empty<string>();
                    if (actual.Length != expected.Length)
                        throw new ArgumentException($"Invalid events for scene {id}.", nameof(data));

                    foreach (string sceneEvent in expected)
                    {
                        if (Array.IndexOf(actual, sceneEvent) < 0)
                            throw new ArgumentException($"Scene {id} requires event {sceneEvent}.", nameof(data));
                    }

                    indices.Add(id, index);
                    sceneEvents[index] = expected;
                    index++;
                }
            }

            if (index != scenes.Length)
                throw new ArgumentException("Unexpected scenes after 12.08.", nameof(data));

            introChoiceIndex = indices["01.03"];
            sleepEndingIndex = indices["01.04"];
            Items = items.AsReadOnly();
            Skills = skills.AsReadOnly();
            Restart();
        }

        public SceneData CurrentScene => scenes[CheckpointIndex];
        public int CheckpointIndex { get; private set; }
        public bool NeedsIntroChoice => CheckpointIndex == introChoiceIndex;
        public bool IsFinished => CheckpointIndex == sleepEndingIndex || CheckpointIndex == scenes.Length - 1;
        public IReadOnlyList<string> Items { get; }
        public IReadOnlyList<string> Skills { get; }
        public bool ThirstActive { get; private set; }
        public bool TabletInHand => ItemsConfiscated && confiscatedItems.Contains("tablet");
        public bool ItemsConfiscated { get; private set; }
        public CampaignForm Form { get; private set; }
        public bool InChariot { get; private set; }
        public bool Blackout { get; private set; }

        public void Restart()
        {
            items.Clear();
            skills.Clear();
            confiscatedItems.Clear();
            ThirstActive = false;
            ItemsConfiscated = false;
            Form = CampaignForm.Normal;
            InChariot = false;
            Blackout = false;
            EnterScene(0);
        }

        public bool Advance()
        {
            if (NeedsIntroChoice || IsFinished)
                return false;

            EnterScene(CheckpointIndex + 1);
            return true;
        }

        public bool ChooseIntro(bool wakeUp)
        {
            if (!NeedsIntroChoice)
                return false;

            EnterScene(wakeUp ? sleepEndingIndex + 1 : sleepEndingIndex);
            return true;
        }

        public bool RestoreCheckpoint(int sceneIndex)
        {
            if (sceneIndex < 0 || sceneIndex >= scenes.Length)
                return false;

            Restart();
            for (int index = 1; index <= sceneIndex; index++)
            {
                if (index != sleepEndingIndex || index == sceneIndex)
                    EnterScene(index);
            }

            return true;
        }

        public bool JumpToScene(string sceneId)
        {
            return sceneId != null && indices.TryGetValue(sceneId, out int index) && RestoreCheckpoint(index);
        }

        private void EnterScene(int index)
        {
            CheckpointIndex = index;
            foreach (string sceneEvent in sceneEvents[index])
                ApplyEvent(sceneEvent);
        }

        private void ApplyEvent(string sceneEvent)
        {
            if (sceneEvent.StartsWith("give:", StringComparison.Ordinal))
            {
                AddSlot(items, sceneEvent.Substring("give:".Length));
                return;
            }

            if (sceneEvent.StartsWith("learn:", StringComparison.Ordinal))
            {
                AddSlot(skills, sceneEvent.Substring("learn:".Length));
                return;
            }

            switch (sceneEvent)
            {
                case "thirst_on":
                    ThirstActive = true;
                    break;
                case "cure":
                    ThirstActive = false;
                    break;
                case "confiscate":
                    confiscatedItems.AddRange(items);
                    items.Clear();
                    ItemsConfiscated = true;
                    break;
                case "use_tablet":
                    items.Remove("tablet");
                    confiscatedItems.Remove("tablet");
                    AddSlot(skills, "special");
                    break;
                case "restore":
                    foreach (string item in confiscatedItems)
                        AddSlot(items, item);
                    confiscatedItems.Clear();
                    ItemsConfiscated = false;
                    break;
                case "involuntary":
                    Form = CampaignForm.Involuntary;
                    break;
                case "face_return":
                    Form = CampaignForm.Normal;
                    break;
                case "permanent":
                    Form = CampaignForm.Permanent;
                    break;
                case "chariot":
                    InChariot = true;
                    break;
                case "dismount":
                    InChariot = false;
                    break;
                case "blackout":
                    Blackout = true;
                    break;
                default:
                    throw new InvalidOperationException($"Unhandled campaign event {sceneEvent}.");
            }
        }

        private static void AddSlot(List<string> slots, string slot)
        {
            if (!slots.Contains(slot))
                slots.Add(slot);
        }
    }
}
