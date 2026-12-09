#!/usr/bin/env python3
"""Small deterministic rule tests for Aether Rift v0.9.0; not a Unity runtime test."""
from __future__ import annotations

HERO_COUNT = 10
MAX_RANKS = 18


def check_bot_rosters() -> None:
    for selected in range(HERO_COUNT):
        bot_picks = [(selected + max(1, slot)) % HERO_COUNT for slot in range(1, 10)]
        assert len(bot_picks) == 9
        assert len(set(bot_picks)) == 9
        assert selected not in bot_picks


def check_skill_gates() -> None:
    assert [1 + rank * 2 for rank in range(5)] == [1, 3, 5, 7, 9]
    assert [6 + rank * 5 for rank in range(3)] == [6, 11, 16]
    assert (3 * 5 + 3) == MAX_RANKS


def simulate_ai_skill_spending() -> None:
    level = 1
    points = 1
    ranks = [0, 0, 0, 0]
    while level < 20:
        level += 1
        if sum(ranks) + points < MAX_RANKS:
            points += 1
        guard = 32
        while points > 0 and guard > 0:
            guard -= 1
            slot = -1
            if ranks[3] < 3 and level >= 6 + ranks[3] * 5:
                slot = 3
            else:
                for i in range(3):
                    if ranks[i] < 5 and level >= 1 + ranks[i] * 2:
                        slot = i
                        break
            if slot < 0:
                break
            ranks[slot] += 1
            points -= 1
    assert sum(ranks) == MAX_RANKS, (ranks, points)
    assert ranks == [5, 5, 5, 3], ranks
    assert points == 0, points


def main() -> None:
    check_bot_rosters()
    check_skill_gates()
    simulate_ai_skill_spending()
    print("PASS: all ten player selections produce nine distinct non-player bot heroes.")
    print("PASS: regular skill gates are levels 1/3/5/7/9; ultimate gates are 6/11/16.")
    print("PASS: AI can spend exactly 18 ranks by level 20 without unused excess points.")
    print("NOTE: deterministic gameplay-rule simulation only; not Unity Play Mode or Android device testing.")


if __name__ == "__main__":
    main()
