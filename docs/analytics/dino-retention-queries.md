# Dino: how long children stay, how often they listen, what trial users do (Slice 500)

Dataset `dino_usage` (production; the TestFlight twin is `dino_usage_beta`, never mixed). Read-only token `CF_ANALYTICS_READ_TOKEN`, through the `analytics-query` agent. Raw rows live about three months; the long-term totals are in the D1 table `retention_stats` (see the end).

Columns added or changed by Slice 500 (from the first build that ships it; older builds store `none` and `double7`/`double8` = 0):

- `blob18` install age: `first`, `d0`, `d1_7`, `d8_30`, `m1_3` (31-90 days), `m3_6` (91-180), `m6_9` (181-270), `m9_12` (271-365), `y1` (366-730), `y2` (731-1095), `y3` (1096-1460), `y4` (1461-1825), `y5_plus` (over 1825). Older builds still send `d31_plus`.
- `blob19` launch number: `1`, `2`, `3_5`, `6_20`, `21_100`, `100_plus`. Older builds still send `2_5` and `21_plus`.
- `double7` listen range of this phone, the listen being counted included: 0 none (no listen field, an older build), 1 `0` (no listen yet), 2 `1`, 3 `2`, 4 `3_5`, 5 `6_20`, 6 `21_100`, 7 `100_plus`. It is the 1-based position in `LISTEN_NUMBERS` (`worker/events.ts`), not a count.
- `double8` plan state: 0 none, 1 `never`, 2 `trial_d1_2`, 3 `trial_d3_5`, 4 `trial_d6_7`, 5 `paid`, 6 `expired`. The 1-based position in `PLAN_STATES`.

Every count is a sample-weighted event, so always `SUM(_sample_interval * double1)`, never `COUNT()`. There is no phone id, so every number below counts events (openings, listens), never phones. Leave out the speakers: `blob7 NOT IN ('sonos', 'alexa')`.

The two decode snippets used below:

```sql
CASE double7 WHEN 1 THEN '0' WHEN 2 THEN '1' WHEN 3 THEN '2' WHEN 4 THEN '3_5' WHEN 5 THEN '6_20' WHEN 6 THEN '21_100' WHEN 7 THEN '100_plus' ELSE 'none' END AS listen_range
CASE double8 WHEN 1 THEN 'never' WHEN 2 THEN 'trial_d1_2' WHEN 3 THEN 'trial_d3_5' WHEN 4 THEN 'trial_d6_7' WHEN 5 THEN 'paid' WHEN 6 THEN 'expired' ELSE 'none' END AS plan_state
```

## Still using the app after a week, a month

Openings by how long ago the app was first opened, per day (the share of openings from phones past their first week is the "still around" signal; it is a count of openings, not of phones):

```sql
SELECT formatDateTime(timestamp, '%Y-%m-%d') AS day, blob18 AS install_age, SUM(_sample_interval * double1) AS openings
FROM dino_usage
WHERE blob1 = 'app_opened' AND blob7 NOT IN ('sonos', 'alexa') AND blob18 <> 'none' AND timestamp > NOW() - INTERVAL '30' DAY
GROUP BY day, install_age
ORDER BY day, install_age
```

Past the first week, past the first month (older builds' `d31_plus` counts as past the month):

```sql
SELECT
  SUM(_sample_interval * double1) AS openings,
  SUM(CASE WHEN blob18 NOT IN ('first', 'd0', 'd1_7') THEN _sample_interval * double1 ELSE 0 END) AS after_first_week,
  SUM(CASE WHEN blob18 NOT IN ('first', 'd0', 'd1_7', 'd8_30') THEN _sample_interval * double1 ELSE 0 END) AS after_first_month
FROM dino_usage
WHERE blob1 = 'app_opened' AND blob7 NOT IN ('sonos', 'alexa') AND blob18 <> 'none' AND timestamp > NOW() - INTERVAL '30' DAY
```

## How often they listen

Listens (`book_listened`, 30 s of played audio) by this phone's listen number, with the app's language and the language the book was played in:

```sql
SELECT CASE double7 WHEN 1 THEN '0' WHEN 2 THEN '1' WHEN 3 THEN '2' WHEN 4 THEN '3_5' WHEN 5 THEN '6_20' WHEN 6 THEN '21_100' WHEN 7 THEN '100_plus' ELSE 'none' END AS listen_range,
  blob17 AS app_language, blob3 AS playback_language, SUM(_sample_interval * double1) AS listens
FROM dino_usage
WHERE blob1 = 'book_listened' AND blob7 NOT IN ('sonos', 'alexa') AND double7 > 0
GROUP BY listen_range, app_language, playback_language
ORDER BY listens DESC
```

## Listens by plan state

```sql
SELECT CASE double8 WHEN 1 THEN 'never' WHEN 2 THEN 'trial_d1_2' WHEN 3 THEN 'trial_d3_5' WHEN 4 THEN 'trial_d6_7' WHEN 5 THEN 'paid' WHEN 6 THEN 'expired' ELSE 'none' END AS plan_state,
  SUM(_sample_interval * double1) AS listens
FROM dino_usage
WHERE blob1 = 'book_listened' AND blob7 NOT IN ('sonos', 'alexa') AND double8 > 0 AND timestamp > NOW() - INTERVAL '30' DAY
GROUP BY plan_state
ORDER BY listens DESC
```

## What phones do after the trial ended

Everything a phone whose plan state is `expired` does (no id: this reads all such phones together, never one phone). Openings and listens per day, and which books they still listen to:

```sql
SELECT formatDateTime(timestamp, '%Y-%m-%d') AS day, blob1 AS event, SUM(_sample_interval * double1) AS events
FROM dino_usage
WHERE double8 = 6 AND blob1 IN ('app_opened', 'book_listened') AND blob7 NOT IN ('sonos', 'alexa')
GROUP BY day, event
ORDER BY day, event
```

```sql
SELECT blob2 AS book, SUM(_sample_interval * double1) AS listens
FROM dino_usage
WHERE double8 = 6 AND blob1 = 'book_listened' AND blob7 NOT IN ('sonos', 'alexa')
GROUP BY book
ORDER BY listens DESC
LIMIT 20
```

The store side of churn (trials started, cancelled, expired) is the Worker's own `store` rows (Slice 458, `blob1 = 'store'`, `blob9` detail), read next to these.

## The long-term totals (D1 `retention_stats`)

The hourly rollup copies `app_opened` and `book_listened` into D1 per day, so history survives past Analytics Engine's three months. One row per day x event x install age x launch range x listen range x plan state x app language x playback language; `value` is the weighted sum. Read with `npx wrangler d1 execute dino-stats --remote --command "<sql>"` (read-only SQL), or on the stats page, "Staying with you".

```sql
SELECT install_age, SUM(value) AS openings FROM retention_stats WHERE event = 'app_opened' AND day BETWEEN '2026-12-01' AND '2026-12-31' GROUP BY install_age;
SELECT plan_state, listen_no, SUM(value) AS listens FROM retention_stats WHERE event = 'book_listened' GROUP BY plan_state, listen_no ORDER BY listens DESC;
```
