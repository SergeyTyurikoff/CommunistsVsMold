using System;

namespace Kommunisty.Games1
{
    internal sealed class PackGrid
    {
        internal const int LegacyCount = 11, Count = 15, Cols = 10, Rows = 4, WeaponCount = 7;

        private const int CellCount = Cols * Rows;
        private const int AllItems = (1 << Count) - 1;
        private const string PositionCodes = "-0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcd";

        private static readonly int[] PlacementOrder = { 3, 4, 2, 5, 0, 1, 6, 7, 8, 9, 10, 11, 12, 13, 14 };

        // These anchors fit the entire catalog at once, so any subset also fits.
        private static readonly int[] RepackCells = { 0, 2, 3, 7, 10, 12, 13, 14, 15, 16, 23, 24, 26, 27, 29 };

        private readonly int[] _cells = new int[Count];
        private int _ownedMask;
        private string _pendingRestore = String.Empty;
        internal int Reserve { get; private set; } = -1;
        internal int Partner { get; private set; } = -1;

        internal void SetPair(int reserve, int partner)
        {
            Reserve = reserve;
            Partner = partner;
        }

        internal string SavePair() => new string(new[] { PositionCodes[Reserve + 1], PositionCodes[Partner + 1] });

        internal static bool ReadPair(string pair, out int reserve, out int partner)
        {
            reserve = partner = -1;
            if (pair.Length != 2)
                return false;
            int first = PositionCodes.IndexOf(pair[0]), second = PositionCodes.IndexOf(pair[1]);
            if (first < 0 || first > WeaponCount || second < 0 || second > WeaponCount ||
                (first == 0 ? second != 0 : first == second))
                return false;
            reserve = first - 1;
            partner = second - 1;
            return true;
        }

        internal PackGrid()
        {
            for (int id = 0; id < Count; id++)
                _cells[id] = -1;
        }

        internal static int Width(int id) => id switch
        {
            0 or 4 or 11 or 13 => 2,
            2 => 4,
            3 => 3,
            >= 0 and < Count => 1,
            _ => 0
        };

        internal static int Height(int id) => id switch
        {
            3 or 4 or 5 or 12 => 2,
            >= 0 and < Count => 1,
            _ => 0
        };

        internal int Cell(int id) => id >= 0 && id < Count ? _cells[id] : -1;

        internal int At(int cell)
        {
            if (cell < 0 || cell >= CellCount)
                return -1;

            ulong bit = 1UL << cell;
            for (int id = 0; id < Count; id++)
            {
                if ((Footprint(id, _cells[id]) & bit) != 0)
                    return id;
            }
            return -1;
        }

        internal void Sync(int ownedMask)
        {
            ownedMask &= AllItems;
            string restored = _pendingRestore;
            if (ownedMask == _ownedMask && restored.Length == 0)
                return;

            _ownedMask = ownedMask;
            _pendingRestore = String.Empty;

            ulong occupied = 0;
            int restoredMask = 0;
            if (restored.Length != 0)
            {
                for (int id = 0; id < Count; id++)
                {
                    int itemBit = 1 << id;
                    int cell = PositionCodes.IndexOf(restored[id]) - 1;
                    if ((ownedMask & itemBit) == 0 || cell < 0)
                        continue;

                    _cells[id] = cell;
                    restoredMask |= itemBit;
                    occupied |= Footprint(id, cell);
                }
            }

            for (int id = 0; id < Count; id++)
            {
                int itemBit = 1 << id;
                if ((restoredMask & itemBit) != 0)
                    continue;

                ulong footprint = Footprint(id, _cells[id]);
                if ((ownedMask & itemBit) == 0 || (occupied & footprint) != 0)
                    _cells[id] = -1;
                else
                    occupied |= footprint;
            }

            if (TryPlaceMissing(ownedMask, occupied, 0))
                return;

            for (int id = 0; id < Count; id++)
                _cells[id] = (ownedMask & (1 << id)) != 0 ? RepackCells[id] : -1;
        }

        // Purchasing must never rearrange items that the player placed manually.
        internal bool CanAdd(int id)
        {
            if (Cell(id) >= 0) return true;
            ulong occupied = 0;
            for (int j = 0; j < Count; ++j) occupied |= Footprint(j, _cells[j]);
            for (int c = 0; c < CellCount; ++c)
            {
                ulong footprint = Footprint(id, c);
                if (footprint != 0 && (occupied & footprint) == 0) return true;
            }
            return false;
        }

        internal bool CanMove(int id,int toCell) => TryMove(id,toCell,false);
        internal bool Move(int id,int toCell) => TryMove(id,toCell,true);
        private bool TryMove(int id, int toCell, bool apply)
        {
            int fromCell = Cell(id);
            if (fromCell < 0)
                return false;

            ulong target = Footprint(id, toCell);
            if (target == 0)
                return false;

            int other = -1;
            ulong occupied = 0;
            for (int item = 0; item < Count; item++)
            {
                if (item == id)
                    continue;

                ulong footprint = Footprint(item, _cells[item]);
                if ((target & footprint) == 0)
                {
                    occupied |= footprint;
                    continue;
                }

                if (other >= 0)
                    return false;
                other = item;
            }

            if (other >= 0)
            {
                ulong swap = Footprint(other, fromCell);
                if (swap == 0 || (swap & (target | occupied)) != 0)
                    return false;
                if(apply)_cells[other] = fromCell;
            }

            if(apply)_cells[id] = toCell;
            return true;
        }

        internal string Save()
        {
            if (_pendingRestore.Length != 0)
                return _pendingRestore + SavePair();
            var encoded = new char[Count];
            for (int id = 0; id < Count; id++)
                encoded[id] = PositionCodes[_cells[id] + 1];
            return new string(encoded) + SavePair();
        }

        internal bool Restore(string encoded)
        {
            if (encoded != null && (encoded.Length == LegacyCount || encoded.Length == LegacyCount + 2))
                encoded = encoded.Insert(LegacyCount, new string('-', Count - LegacyCount));
            if (encoded == null || (encoded.Length != Count && encoded.Length != Count + 2))
                return false;

            ulong occupied = 0;
            for (int id = 0; id < Count; id++)
            {
                char code = encoded[id];
                if (code == '-')
                    continue;

                ulong footprint = Footprint(id, PositionCodes.IndexOf(code) - 1);
                if (footprint == 0 || (occupied & footprint) != 0)
                    return false;
                occupied |= footprint;
            }

            if (encoded.Length != Count)
            {
                if (!ReadPair(encoded.Substring(Count), out int reserve, out int partner))
                    return false;
                SetPair(reserve, partner);
            }

            // Sync applies these positions only to items in the authoritative mask.
            _pendingRestore = encoded.Substring(0, Count);
            return true;
        }

        private bool TryPlaceMissing(int ownedMask, ulong occupied, int orderIndex)
        {
            if (orderIndex == Count)
                return true;

            int id = PlacementOrder[orderIndex];
            if ((ownedMask & (1 << id)) == 0 || _cells[id] >= 0)
                return TryPlaceMissing(ownedMask, occupied, orderIndex + 1);

            for (int cell = 0; cell < CellCount; cell++)
            {
                ulong footprint = Footprint(id, cell);
                if (footprint == 0 || (occupied & footprint) != 0)
                    continue;

                _cells[id] = cell;
                if (TryPlaceMissing(ownedMask, occupied | footprint, orderIndex + 1))
                    return true;
            }

            _cells[id] = -1;
            return false;
        }

        private static ulong Footprint(int id, int cell)
        {
            if (cell < 0 || cell >= CellCount)
                return 0;

            int width = Width(id);
            int height = Height(id);
            if (cell % Cols + width > Cols || cell / Cols + height > Rows)
                return 0;

            ulong row = ((1UL << width) - 1) << cell;
            return height == 2 ? row | (row << Cols) : row;
        }
    }
}
