# Stadium, Supporters and Commercial Systems

## Stadiums
Each club owns a named stadium with a generated capacity and condition rating. Capacity is scaled by domestic league tier and country strength. Stadium condition influences demand and can be restored through paid maintenance. Clubs can expand capacity, subject to a hard maximum, with the expense recorded in the club financial ledger.

## Supporters and attendance
Supporters have a persistent base, loyalty, mood and expectations. Attendance demand responds to club reputation, opponent reputation, match importance, supporter sentiment, stadium condition and a deterministic matchday weather factor. Actual attendance is capped by stadium capacity.

A match result changes supporter mood; wins can improve loyalty, while poor results can reduce it for clubs with high expectations.

## Ticketing
Clubs set general, premium and family ticket prices. The matchday calculation allocates attendance across these categories and records ticket income as a unique financial transaction.

## Sponsorships
A sponsorship agreement has an identity, sponsor, date range, annual value, win bonus and clean-sheet bonus. Every generated club starts with a tier-scaled primary sponsor contract. Annual value is distributed across twelve monthly instalments, with remainder units assigned to the earliest months of each contract year so the full annual value is paid exactly. Instalments are recorded at most once per sponsor per calendar month. Match bonuses are recorded separately and only while the agreement is active.

## Club reputation
Reputation is a long-term 1–100 measure. Initial reputation reflects country strength and league tier. Results against stronger or weaker opponents affect it, with more important fixtures weighted more heavily. Promotion and relegation can also adjust reputation. Peak reputation is retained.

## Full-world integration
Every simulated domestic home fixture creates one matchday report, calculates attendance, updates supporters and reputation, and posts ticket and sponsor income to the home club's existing financial ledger. Match identifiers prevent duplicate commercial processing.

## Validation
The editor validation covers tier-scaled stadiums and supporter bases, attendance capacity limits, ticket receipts, exact annual sponsor instalment totals, duplicate monthly payments, sponsor bonuses, supporter mood, reputation, stadium expansion and maintenance, duplicate match protection, and full-world matchday report coverage. Financial forecasts include preventive stadium maintenance whenever the stadium enters the maintenance threshold.

## Not yet included
- Unity user interface for stadium, ticketing, supporter and sponsor management.
- Away-fan allocation and separate away-ticket income.
- Multi-year sponsor negotiation, competing offers and sponsor reputation.
- Stadium construction projects with staged completion.
- Detailed seating blocks, accessibility, safety certification and variable pricing by match category.
