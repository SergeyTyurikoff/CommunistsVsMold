using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Kommunisty.Games1
{
    public static class CampaignFlowChecks
    {
        public static int Main()
        {
            try
            {
                CheckValidation();
                CheckIntroAndReplay();
                CheckEvents();
                Console.WriteLine("CampaignFlow checks passed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static void CheckValidation()
        {
            ExpectInvalid(new CampaignData());

            CampaignData data = CreateData();
            data.scenes[1] = null;
            ExpectInvalid(data);

            data = CreateData();
            data.scenes[1].id = "01.01";
            ExpectInvalid(data);

            data = CreateData();
            data.scenes = data.scenes.Where(scene => scene.id != "04.02").ToArray();
            ExpectInvalid(data);

            data = CreateData();
            data.scenes[11].id = "01.12";
            ExpectInvalid(data);

            data = CreateData();
            data.scenes = data.scenes.Concat(new[] { new SceneData { id = "12.09" } }).ToArray();
            ExpectInvalid(data);

            data = CreateData();
            data.scenes.Single(scene => scene.id == "02.02").events = new[] { "learn:move", "learn:move" };
            ExpectInvalid(data);

            data = CreateData();
            data.scenes[0].events = new[] { "give:obrez" };
            ExpectInvalid(data);
        }

        private static void CheckIntroAndReplay()
        {
            CampaignData data = CreateData();
            var flow = new CampaignFlow(data);
            var replay = new CampaignFlow(data);

            Check(!flow.ChooseIntro(true), "Choice is available only in the intro scene.");
            Check(flow.Advance() && flow.Advance() && flow.NeedsIntroChoice, "Intro choice at 01.03.");
            Check(!flow.Advance() && flow.CurrentScene.id == "01.03", "Advance waits for the choice.");
            Check(flow.ChooseIntro(false) && flow.CurrentScene.id == "01.04", "Sleep route reaches 01.04.");
            Check(flow.IsFinished && !flow.Advance() && !flow.ChooseIntro(true), "Sleep route ends at 01.04.");
            Check(replay.RestoreCheckpoint(flow.CheckpointIndex) && replay.IsFinished, "Restore the sleep ending.");
            Check(replay.JumpToScene("01.04") && replay.IsFinished, "Jump to the sleep ending.");

            flow.Restart();
            for (int index = 0; index < data.scenes.Length; index++)
            {
                string id = data.scenes[index].id;
                if (id == "01.04")
                    continue;

                Check(flow.CheckpointIndex == index && flow.CurrentScene.id == id, $"Normal route at {id}.");
                Check(replay.RestoreCheckpoint(index), $"Restore checkpoint at {id}.");
                CheckSameProgress(flow, replay);
                Check(replay.JumpToScene(id), $"Jump to {id}.");
                CheckSameProgress(flow, replay);

                if (flow.NeedsIntroChoice)
                    Check(flow.ChooseIntro(true), "Wake route starts at 01.05.");
                else if (index < data.scenes.Length - 1)
                    Check(flow.Advance(), $"Advance from {id}.");
            }

            Check(flow.IsFinished && !flow.Advance() && flow.Blackout, "Wake route ends in blackout at 12.08.");
            Check(!replay.RestoreCheckpoint(-1) && !replay.RestoreCheckpoint(data.scenes.Length), "Reject invalid indices.");
            Check(!replay.JumpToScene(null) && !replay.JumpToScene("01.12") && !replay.JumpToScene("12.09"), "Reject unknown scenes.");
            CheckSameProgress(flow, replay);
        }

        private static void CheckEvents()
        {
            var flow = new CampaignFlow(CreateData());
            Check(flow.JumpToScene("02.02") && flow.ThirstActive, "Thirst begins in chapter 02.");
            Check(flow.Items.SequenceEqual(new[] { "obrez", "water" }) && flow.Skills.SequenceEqual(new[] { "move" }), "Chapter 02 slots.");
            Check(flow.JumpToScene("03.08") && !flow.ThirstActive && flow.Skills.Contains("turbo"), "Cure and turbo.");
            Check(flow.JumpToScene("06.05") && flow.Items.Contains("tablet"), "Tablet available before confiscation.");
            Check(flow.Advance() && flow.ItemsConfiscated && flow.Items.Count == 0, "Confiscation clears available items.");
            Check(flow.Skills.SequenceEqual(new[] { "move", "turbo", "bounce" }), "Confiscation preserves skills.");
            Check(flow.JumpToScene("07.03") && flow.Items.Count == 0 && flow.Skills.Contains("special"), "Tablet opens special during confiscation.");
            Check(flow.JumpToScene("07.08") && !flow.ItemsConfiscated, "Items restored in 07.08.");
            Check(flow.JumpToScene("07.08"), "Repeat jump to 07.08.");
            Check(flow.Items.SequenceEqual(new[] { "obrez", "water", "pistol", "mosin", "green", "maxim" }), "Restored items, spent tablet and no duplicates.");
            Check(flow.Skills.SequenceEqual(new[] { "move", "turbo", "bounce", "special" }), "Learned skills without duplicates.");
            Check(flow.JumpToScene("08.02") && flow.Items.Contains("gas"), "Gas acquired.");
            Check(flow.JumpToScene("10.10") && flow.Form == CampaignForm.Involuntary, "Involuntary form.");
            Check(flow.JumpToScene("10.16") && flow.Form == CampaignForm.Permanent, "Permanent form.");
            Check(flow.JumpToScene("11.01") && flow.InChariot, "Mount chariot.");
            Check(flow.JumpToScene("11.07") && !flow.InChariot && flow.Form == CampaignForm.Permanent, "Dismount with permanent form.");
            Check(flow.JumpToScene("12.08") && flow.Blackout, "Blackout activates on entry.");

            flow.Restart();
            Check(flow.CurrentScene.id == "01.01" && flow.CheckpointIndex == 0 && !flow.NeedsIntroChoice && !flow.IsFinished, "Restart at the beginning.");
            Check(flow.Items.Count == 0 && flow.Skills.Count == 0 && flow.Form == CampaignForm.Normal, "Restart clears slots and form.");
            Check(!flow.ThirstActive && !flow.ItemsConfiscated && !flow.InChariot && !flow.Blackout, "Restart clears flags.");
        }

        private static void CheckSameProgress(CampaignFlow expected, CampaignFlow actual)
        {
            string id = expected.CurrentScene.id;
            Check(expected.CheckpointIndex == actual.CheckpointIndex && id == actual.CurrentScene.id, $"Replayed scene at {id}.");
            Check(expected.NeedsIntroChoice == actual.NeedsIntroChoice && expected.IsFinished == actual.IsFinished, $"Replayed route at {id}.");
            Check(expected.Items.SequenceEqual(actual.Items) && expected.Skills.SequenceEqual(actual.Skills), $"Replayed slots at {id}.");
            Check(expected.ThirstActive == actual.ThirstActive && expected.ItemsConfiscated == actual.ItemsConfiscated &&
                expected.Form == actual.Form && expected.InChariot == actual.InChariot && expected.Blackout == actual.Blackout,
                $"Replayed flags at {id}.");
        }

        private static CampaignData CreateData()
        {
            int[] playableLines = { 11, 9, 14, 7, 5, 9, 8, 4, 5, 16, 7, 8 };
            var eventsByScene = new Dictionary<string, string[]>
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
                { "07.08", new[] { "restore" } },
                { "08.02", new[] { "give:gas" } },
                { "09.05", new[] { "give:conductor" } },
                { "10.10", new[] { "involuntary" } },
                { "10.12", new[] { "face_return" } },
                { "10.16", new[] { "permanent" } },
                { "11.01", new[] { "chariot" } },
                { "11.07", new[] { "dismount" } },
                { "12.08", new[] { "blackout" } }
            };

            var scenes = new List<SceneData>();
            for (int chapter = 1; chapter <= playableLines.Length; chapter++)
            {
                string chapterId = chapter.ToString("00", CultureInfo.InvariantCulture);
                for (int line = 1; line <= playableLines[chapter - 1]; line++)
                {
                    string id = chapterId + "." + line.ToString("00", CultureInfo.InvariantCulture);
                    eventsByScene.TryGetValue(id, out string[] sceneEvents);
                    scenes.Add(new SceneData { id = id, chapter = chapterId, events = sceneEvents });
                }
            }

            return new CampaignData { scenes = scenes.ToArray() };
        }

        private static void ExpectInvalid(CampaignData data)
        {
            try
            {
                new CampaignFlow(data);
            }
            catch (ArgumentException)
            {
                return;
            }

            throw new InvalidOperationException("Invalid campaign data was accepted.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
