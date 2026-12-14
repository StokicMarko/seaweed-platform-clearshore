-- Empties all content so seed_demo.py can load the demo data.
-- Keeps users, countries and technologies. Country deployments go back to empty rows.
-- Cannot be undone: run it only on a database where the content may be lost.

BEGIN;

TRUNCATE change_request, media_file, media_technology, media_item, news_item, reference_adjustment RESTART IDENTITY;

UPDATE country_deployment
SET kilometers_of_mesh = 0,
    number_of_devices  = 0,
    photo              = NULL,
    info_en            = '',
    info_es            = '',
    info_fr            = '',
    published_at       = now(),
    updated_at         = now();

COMMIT;
