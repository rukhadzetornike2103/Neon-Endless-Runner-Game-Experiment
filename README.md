Neon Endless Runner – Backend Experiment

This repo is the backend / systems layer for a neon-themed endless runner mini-arcade built in Unity (C#). It focuses on game flow, difficulty logic, and math-driven systems rather than final art or UI polish.

What this project is

A multi–mini-game runner: the player is shuffled through different micro-games (e.g. vertical “Up & Away”, swing traversal, maze segments) with smooth, animated transitions.

Each segment runs for a random time window (e.g. ~30–60 seconds), then hands the player off to the next game with a countdown + custom transition animation.

Everything is built to be portrait-first mobile, with hooks for ads, coins, avatars, and revives later.

Core logic & architecture

GameRotationDirector: central brain that does shuffle-without-repeat, segment timing, countdown overlays, and orientation handling.

RunMeta: lightweight meta-layer that tracks per-mini visit counts and difficulty cycles across a run.

Per-game difficulty ramps: each mini-game reads its current cycle and scales:

spawn rates, obstacle mixes, and speeds

safe gaps / reaction windows

special patterns (e.g. tighter gates, trickier swing anchors, denser hazards)

Difficulty ramps are data-driven and designed to feel smooth: no sudden spikes, just gradual increases tied to time-survived and cycle index.

Right now this repo is about the logic, math, and structure that make the arcade feel fair, reactive, and replayable; art, juice, and monetization are intentionally treated as secondary layers on top.
