-- Spreads the published dates of the demo content over the past months.
-- Run once, right after seed_demo.py (ids start at 1 after reset_content.sql).

BEGIN;

UPDATE news_item
SET published_at = now() - make_interval(days => (ARRAY [142, 103, 76, 51, 29, 9])[id]) - interval '3 hours',
    updated_at   = now() - make_interval(days => (ARRAY [142, 103, 76, 51, 29, 9])[id]) - interval '3 hours'
WHERE id BETWEEN 1 AND 6;

UPDATE media_item
SET published_at = now() - make_interval(days => (ARRAY [130, 118, 97, 88, 64, 47, 40, 33, 21, 6])[id]),
    updated_at   = now() - make_interval(days => (ARRAY [130, 118, 97, 88, 64, 47, 40, 33, 21, 6])[id])
WHERE id BETWEEN 1 AND 10;

UPDATE country_deployment
SET published_at = now() - make_interval(days => 20 + (ascii(country_code) * 7 + ascii(substr(country_code, 2))) % 150),
    updated_at   = now() - make_interval(days => 20 + (ascii(country_code) * 7 + ascii(substr(country_code, 2))) % 150)
WHERE kilometers_of_mesh > 0;

UPDATE reference_adjustment
SET published_at = now() - interval '160 days'
WHERE id = 1;

UPDATE change_request
SET created_at = now() - make_interval(hours => 2 + id % 5 * 9)
WHERE status = 'PENDING';

UPDATE change_request
SET created_at = now() - interval '3 days'
WHERE status = 'RETURNED';

COMMIT;
