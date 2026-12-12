SET search_path TO sep3;
INSERT INTO app_user (id, username, password_hash, full_name, role)
VALUES (1, 'main.admin', '$2b$12$NppeF0ftt/jCse6AxpLMou8MP63iKUv433WEGoDc21C3dy7ktBWw.', 'Main Admin', 'MAIN_ADMIN'),
       (2, 'staff.one', '$2b$12$Vqm./4AoAnBnuZ.2NkAeA.Fn1EGgfO0ULu8mAmxtHQ47MhbDlqV6y', 'Staff One', 'STAFF'),
       (3, 'staff.two', '$2b$12$O9QxZUt6anQ7BYSBpBNJQeY/Y06qIqrGjSvvYioWD.IKegLq9B4Mm', 'Staff Two', 'STAFF');

-- Ensure the next automatically generated user ID follows the seeded IDs.
SELECT setval(
               pg_get_serial_sequence('app_user', 'id'),
               (SELECT MAX(id) FROM app_user),
               true
       );

INSERT INTO technology (type)
VALUES ('mesh-boom-hd');

INSERT INTO country (code, name_en, name_es, name_fr)
VALUES ('AG', 'Antigua and Barbuda', 'Antigua y Barbuda', 'Antigua-et-Barbuda'),
       ('AI', 'Anguilla', 'Anguila', 'Anguilla'),
       ('AW', 'Aruba', 'Aruba', 'Aruba'),
       ('BB', 'Barbados', 'Barbados', 'Barbade'),
       ('BL', 'Saint Barthélemy', 'San Bartolomé', 'Saint-Barthélemy'),
       ('BQ', 'Caribbean Netherlands', 'Caribe Neerlandés', 'Pays-Bas caribéens'),
       ('BS', 'Bahamas', 'Bahamas', 'Bahamas'),
       ('BZ', 'Belize', 'Belice', 'Belize'),
       ('CO', 'Colombia', 'Colombia', 'Colombie'),
       ('CR', 'Costa Rica', 'Costa Rica', 'Costa Rica'),
       ('CU', 'Cuba', 'Cuba', 'Cuba'),
       ('CW', 'Curaçao', 'Curazao', 'Curaçao'),
       ('DM', 'Dominica', 'Dominica', 'Dominique'),
       ('DO', 'Dominican Republic', 'República Dominicana', 'République dominicaine'),
       ('GD', 'Grenada', 'Granada', 'Grenade'),
       ('GP', 'Guadeloupe', 'Guadalupe', 'Guadeloupe'),
       ('GT', 'Guatemala', 'Guatemala', 'Guatemala'),
       ('HN', 'Honduras', 'Honduras', 'Honduras'),
       ('HT', 'Haiti', 'Haití', 'Haïti'),
       ('JM', 'Jamaica', 'Jamaica', 'Jamaïque'),
       ('KN', 'Saint Kitts and Nevis', 'San Cristóbal y Nieves', 'Saint-Christophe-et-Niévès'),
       ('KY', 'Cayman Islands', 'Islas Caimán', 'Îles Caïmans'),
       ('LC', 'Saint Lucia', 'Santa Lucía', 'Sainte-Lucie'),
       ('MF', 'Saint Martin', 'San Martín', 'Saint-Martin'),
       ('MQ', 'Martinique', 'Martinica', 'Martinique'),
       ('MS', 'Montserrat', 'Montserrat', 'Montserrat'),
       ('MX', 'Mexico', 'México', 'Mexique'),
       ('NI', 'Nicaragua', 'Nicaragua', 'Nicaragua'),
       ('PA', 'Panama', 'Panamá', 'Panama'),
       ('PR', 'Puerto Rico', 'Puerto Rico', 'Porto Rico'),
       ('SX', 'Sint Maarten', 'Sint Maarten', 'Sint Maarten'),
       ('TC', 'Turks and Caicos Islands', 'Islas Turcas y Caicos', 'Îles Turques-et-Caïques'),
       ('TT', 'Trinidad and Tobago', 'Trinidad y Tobago', 'Trinité-et-Tobago'),
       ('VC', 'Saint Vincent and the Grenadines', 'San Vicente y las Granadinas', 'Saint-Vincent-et-les-Grenadines'),
       ('VE', 'Venezuela', 'Venezuela', 'Venezuela'),
       ('VG', 'British Virgin Islands', 'Islas Vírgenes Británicas', 'Îles Vierges britanniques'),
       ('VI', 'U.S. Virgin Islands', 'Islas Vírgenes de los Estados Unidos', 'Îles Vierges des États-Unis');
-- One empty deployment per country, so Manage countries only ever edits.
-- Rerun-safe: country_code is UNIQUE, so existing rows are left untouched.
INSERT INTO country_deployment (country_code, kilometers_of_mesh, number_of_devices, photo, info_en, info_es, info_fr)
SELECT code, 0, 0, NULL, '', '', ''
FROM country
    ON CONFLICT (country_code) DO NOTHING;
