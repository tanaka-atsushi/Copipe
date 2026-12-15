namespace Copipe.Model
{
    /// <summary>
    /// 定型文のドラッグ＆ドロップでの並べ替え (入れ替え・グループに入れる)。
    /// グループが自分の中に入って入れ子が輪になる動きは、できないようにする。
    /// </summary>
    public static class PhraseMoves
    {
        /// <summary>node が target 自身か、target を中に含むグループなら true。</summary>
        public static bool Contains(PhraseNode node, PhraseNode target)
        {
            if (node == null || target == null)
            {
                return false;
            }
            if (node == target)
            {
                return true;
            }
            if (!node.IsGroup)
            {
                return false;
            }
            foreach (PhraseNode child in node.Slots)
            {
                if (child != null && Contains(child, target))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>グループの最初の空きの枠。空きが無ければ末尾の次 (Slots.Count)。</summary>
        public static int FirstEmptySlot(PhraseNode group)
        {
            int index = group.Slots.IndexOf(null);
            return index >= 0 ? index : group.Slots.Count;
        }

        /// <summary>グループの最初の空きの枠に入れる (空きが無ければ末尾に足す)。</summary>
        public static void Place(PhraseNode group, PhraseNode node)
        {
            int index = FirstEmptySlot(group);
            if (index == group.Slots.Count)
            {
                group.Slots.Add(null);
            }
            group.Slots[index] = node;
            group.FitSlots();
        }

        /// <summary>
        /// fromGroup の fromIndex 番目と、toGroup の toIndex 番目を入れ替えられるか (相手が空きなら移動)。
        /// 別の階層どうしでもよい。toIndex は末尾より後ろでもよい (間は空きの枠になる)。
        /// </summary>
        public static bool CanSwap(PhraseNode fromGroup, int fromIndex, PhraseNode toGroup, int toIndex)
        {
            PhraseNode node = SlotAt(fromGroup, fromIndex);
            if (node == null || toGroup == null || !toGroup.IsGroup || toIndex < 0)
            {
                return false;
            }
            if (fromGroup == toGroup && fromIndex == toIndex)
            {
                return false;
            }
            // 動かす項目が、移り先の階層を中に含むなら輪になる
            if (Contains(node, toGroup))
            {
                return false;
            }
            // 入れ替えの相手が、元の階層を中に含むなら輪になる
            PhraseNode other = toGroup.SlotAt(toIndex);
            return !Contains(other, fromGroup);
        }

        /// <summary>入れ替える (相手が空きなら移動)。できなければ何もせず false。</summary>
        public static bool Swap(PhraseNode fromGroup, int fromIndex, PhraseNode toGroup, int toIndex)
        {
            if (!CanSwap(fromGroup, fromIndex, toGroup, toIndex))
            {
                return false;
            }
            PhraseNode node = fromGroup.Slots[fromIndex];
            fromGroup.Slots[fromIndex] = toGroup.SlotAt(toIndex);
            toGroup.SetSlot(toIndex, node);
            fromGroup.FitSlots();
            toGroup.FitSlots();
            return true;
        }

        /// <summary>
        /// fromGroup の fromIndex 番目を、グループ target の最初の空きに入れられるか。
        /// 今いる階層・自分自身・自分の中のグループには入れない。
        /// </summary>
        public static bool CanMoveInto(PhraseNode fromGroup, int fromIndex, PhraseNode target)
        {
            PhraseNode node = SlotAt(fromGroup, fromIndex);
            if (node == null || target == null || !target.IsGroup || target == fromGroup)
            {
                return false;
            }
            return !Contains(node, target);
        }

        /// <summary>グループ target の最初の空きに入れる。できなければ何もせず false。</summary>
        public static bool MoveInto(PhraseNode fromGroup, int fromIndex, PhraseNode target)
        {
            if (!CanMoveInto(fromGroup, fromIndex, target))
            {
                return false;
            }
            Place(target, fromGroup.Slots[fromIndex]);
            fromGroup.Slots[fromIndex] = null;
            fromGroup.FitSlots();
            return true;
        }

        private static bool IsSlot(PhraseNode group, int index)
        {
            return group != null && group.IsGroup && index >= 0 && index < group.Slots.Count;
        }

        private static PhraseNode SlotAt(PhraseNode group, int index)
        {
            return IsSlot(group, index) ? group.Slots[index] : null;
        }
    }
}
