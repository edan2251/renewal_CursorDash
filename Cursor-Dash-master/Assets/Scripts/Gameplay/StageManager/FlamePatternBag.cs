using System;
using UnityEngine;

internal enum FlameAttackPattern { Cross, Laser, DoubleLaser, Staggered, Simultaneous }

// Each bag contains one of every unlocked pattern. Only the opening pair is scripted.
internal sealed class FlamePatternBag
{
    internal const int MaxTier = 3;
    private readonly FlameAttackPattern[] bag = new FlameAttackPattern[5];
    private readonly System.Random random = new System.Random();
    private int opening, size, index;
    private FlameAttackPattern previous;

    internal void Reset()
    {
        opening = size = index = 0;
    }

    internal FlameAttackPattern Next(int tier)
    {
        if (opening < 2) {
            previous = opening++ == 0 ? FlameAttackPattern.Cross : FlameAttackPattern.Laser;
            return previous;
        }

        int count = 2 + Mathf.Clamp(tier, 0, MaxTier);
        if (index == size || count != size) {
            bool unlocked = count > Mathf.Max(2, size);
            for (int i = 0; i < count; i++) bag[i] = (FlameAttackPattern)i;
            for (int i = count - 1; i > 0; i--) Swap(i, random.Next(i + 1));
            if (unlocked) Swap(0, Array.IndexOf(bag, (FlameAttackPattern)(count - 1), 0, count));
            else if (bag[0] == previous) Swap(0, random.Next(1, count));
            size = count;
            index = 0;
        }
        previous = bag[index++];
        return previous;
    }

    private void Swap(int a, int b)
    {
        var item = bag[a];
        bag[a] = bag[b];
        bag[b] = item;
    }
}
