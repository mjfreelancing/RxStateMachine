---
id: ADR-0002
title: Keep a proposed fixture decision
status: proposed
date: 2026-01-03
area: api
---

# ADR-0002: Keep a proposed fixture decision

**Summary:** In the context of a fixture, facing a checker that must accept a record that is not yet
accepted, we decided to keep one, to prove that a proposed record is valid, accepting nothing.

## Context and Problem Statement

A proposed record is valid even though no instruction file may cite it yet.

## Considered Options

1. No proposed fixture
2. One proposed record

## Decision Outcome

Chosen option: 2.

### Consequences

- Good, because the status rule is proved.
- Bad, because the fixture must be maintained.

### Confirmation

- Test: the instruction files cite only the accepted record.
