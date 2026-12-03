-- Adds a country_deployment row (0 km, 0 devices, no photo, empty info)
-- for every country that doesn't have one yet. Safe to run repeatedly.
-- Does not touch app_user or any other data.
SET search_path TO sep3;

INSERT INTO country_deployment (country_code, kilometers_of_mesh, number_of_devices, photo, info_en, info_es, info_fr)
SELECT code, 0, 0, NULL, '', '', ''
FROM country
    ON CONFLICT (country_code) DO NOTHING;