# Transfers, contracts and club operations

## Player contracts and career history

Every generated player receives an initial contract with a start date, expiry date and weekly wage derived from their football ability. Contracts can be renewed, transferred to a new club contract, or expire. Expired players can be moved to the global free-agent pool.

Each player retains a permanent transfer history containing date, previous club, destination club, fee, weekly wage, sell-on percentage and conditional add-on bonus. Career totals expose the number of transfers and total recorded fees. Release and free-agent signing entries are also retained.

## Transfer market

`TransferMarket` operates on the generated world and supports:
- Global contracted-player listings and a separate free-agent list.
- Summer window (1 July–31 August) and winter window (1–31 January).
- Transfer offers, selling-club acceptance/rejection and completion.
- Transfer-budget and weekly-wage-budget checks before an offer is created and again before completion.
- Squad eligibility, age limits, capacity and B-team unlock checks.
- Transfer fee accounting in both clubs' financial ledgers.
- Direct release, free-agent signing and automatic expiry processing.
- Contract renewal and optional sell-on / conditional bonus clauses.
- Temporary player loans with a 1–365 day term, a one-time loan fee, parent-club squad restoration and automatic return processing.
- Loaned players retain their permanent parent-club contract and transfer history; the borrowing club registers the player temporarily and assumes the full weekly wage.

A transfer changes the player's club registration while keeping the same player identity and career statistics. A player cannot be purchased from a club after their contract expires; they enter free agency through expiry processing instead.

## Club finances

Each club has a balance, transfer budget, weekly wage budget, player payroll, staff payroll and an immutable transaction history. Transactions are uniquely identified to prevent duplicate payments. Transfer income and expenditure affect both club balance and transfer budget. Weekly payroll can be processed once per unique payroll batch. Sponsorship and prize income can be recorded through the same ledger.

Generated clubs receive different starting balances and budgets according to country strength and league tier. Lower-division clubs begin with smaller resources than top-flight clubs.

## Staff and scouting

Clubs have a staff department supporting head coaches, assistants, goalkeeping coaches, fitness coaches, physios, scouts, directors of football and analysts. Hiring validates weekly wage affordability; staff quality and payroll totals are available to the club model.

A scout can produce a stored report for a player. Reports contain ability and development ranges rather than exact hidden values. Better scouts reduce the uncertainty of their estimates. Reports are stored by player and can be retrieved later.

## Current implementation boundary

These are domain and application systems, not finished Unity screens. The transfer market, finances, staff and scouting can be exercised through code and automated editor validation. Visual transfer negotiations, inbox/news, player-agent conversations, scouting assignments that consume calendar time, loan extensions/early recalls and sell-on/bonus payout triggers remain future work.

## Player loans

A loan can only be arranged during an open transfer window for a player currently registered to another club. The borrowing club must be able to afford the loan fee and the player's full weekly wage, and the loan cannot outlast the player's existing contract or exceed 365 days. The player is temporarily registered in the borrowing club's selected squad without changing their permanent contract or transfer history. At the agreed end date the world daily processor returns the player to the parent club; if academy age progression makes the original age group invalid, the player is placed in the next eligible squad. Active and completed agreements are included in career saves, while older saves without loan data remain supported.
