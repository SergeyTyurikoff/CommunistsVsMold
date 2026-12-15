using System;
using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private const string CheckpointVersion = "1";
        private const int CheckpointRoad = 1, CheckpointDone = 2, CheckpointSecret = 4;

        // Capture at an Input or Tick boundary after Id, OnRoad or Flow.Done changes.
        internal string Checkpoint()
        {
            bool activeSegment = OnRoad || Arena;
            var (coins, water, medicine) = activeSegment ? bagCheckpoint : (Coins, drinks, medkits);
            float position = OnRoad ? origin : Arena ? StationEnd : WorldX;
            float life = activeSegment ? checkpointLife : Life;
            int ammo = Arena ? startAmmo : Ammo;
            float charge = Arena ? 1 : Id == "03.12" ? 0 : Charge;
            string selected = Arena ? startItem : Flow.Selected;
            int flags = (OnRoad ? CheckpointRoad : 0) | (Flow.Done ? CheckpointDone : 0)
                | (Flow.FoundSecret ? CheckpointSecret : 0);

            string body = FormattableString.Invariant(
                $"{CheckpointVersion}|{Id}|{flags}|{position:R}|{life:R}|{coins}|{water}|{medicine}|{ammo}|{charge:R}|{selected}|{Supply}");
            return body + "|" + CheckpointChecksum(body).ToString("X8", CultureInfo.InvariantCulture);
        }

        // Restore into a fresh game. Validate the entire record before changing game state.
        internal bool RestoreCheckpoint(string payload)
        {
            if (string.IsNullOrEmpty(payload) || payload.Length > 128)
                return false;
            int end = payload.LastIndexOf('|');
            if (end < 0 || payload.Length - end != 9)
                return false;
            string body = payload.Substring(0, end);
            if (!uint.TryParse(payload.Substring(end + 1), NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out uint checksum) || checksum != CheckpointChecksum(body))
                return false;

            string[] fields = body.Split('|');
            if (fields.Length != 12 || fields[0] != CheckpointVersion ||
                !TryCheckpointInt(fields[2], CheckpointRoad | CheckpointDone | CheckpointSecret, out int flags) ||
                !TryCheckpointFloat(fields[3], 220, 14500, out float position) ||
                !TryCheckpointFloat(fields[4], 0, 100, out float life) || life <= 0 ||
                !TryCheckpointInt(fields[5], CoinLimit, out int coins) ||
                !TryCheckpointInt(fields[6], WaterLimit, out int water) ||
                !TryCheckpointInt(fields[7], MedkitLimit, out int medicine) ||
                !TryCheckpointInt(fields[8], 6, out int ammo) ||
                !TryCheckpointFloat(fields[9], 0, 1, out float charge))
                return false;

            string scene = fields[1], selected = fields[10], supply = fields[11];
            bool road = (flags & CheckpointRoad) != 0;
            bool done = (flags & CheckpointDone) != 0;
            bool foundSecret = (flags & CheckpointSecret) != 0;
            if (scene.Length != 5 || scene[0] != '0' || scene[1] < '1' || scene[1] > '4' ||
                !ValidCheckpointPosition(scene, road, position) ||
                !ValidCheckpointSelection(scene, selected) ||
                (supply != "" && supply != "drink" && supply != "medkit" && supply != "ammo") ||
                (supply != "" && string.CompareOrdinal(scene, "03.06") < 0) ||
                (ammo > 0 && supply != "ammo") ||
                (foundSecret && string.CompareOrdinal(scene, "02.09") < 0) ||
                (scene == "03.12" && charge != 0) || (scene == "04.06" && charge != 1) ||
                !Flow.RestoreCheckpoint(scene, selected, foundSecret, done))
                return false;

            ResetStage();
            WorldX = position;
            Life = life;
            (Coins, drinks, medkits) = (coins, water, medicine);
            Ammo = ammo;
            Charge = charge;
            Supply = supply;

            if (road)
                StartRoad();
            else if (Arena)
                BeginBattle(false);
            else if (scene == "01.11")
                Emit(400,905,true);
            else if (scene == "04.07")
                Boss = 0;

            return true;
        }

        private static bool ValidCheckpointPosition(string scene, bool road, float position)
        {
            if (road)
            {
                // Match Destination without jumping to the candidate scene during validation.
                int destination = scene switch
                {
                    "01.05" => GalleryEnd, "01.06" => BoilerEnd, "01.08" => HallEnd,
                    "02.02" => Kettle, "02.03" => 9900, "02.08" => 13700,
                    "03.01" => 3200, "03.03" => 5800, "03.04" => 8250, "03.07" => 9900,
                    "03.12" => 12500, "03.13" => 14500,
                    "04.01" => 3380, "04.02" => 7360, "04.03" => StationEnd,
                    _ => 0
                };
                return position < destination;
            }

            return scene switch
            {
                "02.02" or "02.03" or "03.12" => false,
                "04.06" => position == StationEnd,
                // The victory position is inside the arena, ahead of the entry point.
                "04.07" => position >= StationEnd && position <= StationEnd - 360 + 905,
                _ => position <= (scene[1] switch
                {
                    '1' => HallEnd, '2' => 13700, '3' => 14500, _ => StationEnd
                })
            };
        }

        private static bool ValidCheckpointSelection(string scene, string selected)
        {
            if (string.CompareOrdinal(scene, "01.06") < 0)
                return selected == "";
            return selected == "obrez" ||
                (selected == "pistol" && string.CompareOrdinal(scene, "02.06") >= 0) ||
                (selected == "mosin" && string.CompareOrdinal(scene, "03.04") >= 0);
        }

        private static bool TryCheckpointInt(string text, int max, out int value) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= max;

        private static bool TryCheckpointFloat(string text, float min, float max, out float value) =>
            float.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

        private static uint CheckpointChecksum(string text)
        {
            // FNV-1a over the ASCII record, excluding the checksum itself.
            uint hash = 2166136261;
            foreach (char character in text)
                hash = unchecked((hash ^ character) * 16777619u);
            return hash;
        }
    }
}
