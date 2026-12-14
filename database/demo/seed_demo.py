"""Loads the demo content through the REST API, the same way the dashboard does.

Staff members submit, the Main Admin approves, so every rule in the .NET server is applied.
A few requests are left waiting for review (and one returned) to show the review flow.

Run on an empty database (see reset_content.sql), with the data server and WebApi running:
    python database/demo/seed_demo.py [http://localhost:5242]
Then run demo_dates.sql so the published dates are spread over the past months.
Only the Python standard library is needed.
"""
import json
import sys
import uuid
import urllib.error
import urllib.request
from pathlib import Path

API = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5242").rstrip("/")
IMAGES = Path(__file__).parent / "images"

MAIN_ADMIN, STAFF_ONE, STAFF_TWO = 1, 2, 3


# ------------------------------------------------------------------ http helpers

def call(method, path, user, fields=None, files=None, body=None):
    headers = {"X-User-Id": str(user)}
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    elif fields is not None or files is not None:
        boundary = uuid.uuid4().hex
        parts = []
        for name, value in fields or []:
            parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{name}"\r\n\r\n{value}\r\n'.encode())
        for name, file in files or []:
            parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{name}"; filename="{file.name}"\r\n'
                         f'Content-Type: image/jpeg\r\n\r\n'.encode() + file.read_bytes() + b"\r\n")
        parts.append(f"--{boundary}--\r\n".encode())
        data = b"".join(parts)
        headers["Content-Type"] = f"multipart/form-data; boundary={boundary}"
    req = urllib.request.Request(API + path, data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req) as res:
            text = res.read().decode()
            return json.loads(text) if text else None
    except urllib.error.HTTPError as e:
        raise SystemExit(f"{method} {path} failed with {e.code}: {e.read().decode()}")


def texts(prefix, en, es, fr):
    return [(f"{prefix}En", en), (f"{prefix}Es", es), (f"{prefix}Fr", fr)]


def img(name):
    return IMAGES / name


def approve(request):
    call("POST", f"/api/change-requests/{request['id']}/approve", MAIN_ADMIN)


# ------------------------------------------------------------------ content

COUNTRIES = [
    # code, km, devices, photo, info en / es / fr
    ("DO", 9.6, 14, "boom-aerial-punta-cana.jpg",
     "Boom lines protect hotel beaches in Punta Cana and Bávaro, with a collector vessel working the outer edge during peak season.",
     "Las barreras protegen las playas hoteleras de Punta Cana y Bávaro, con un buque recolector trabajando el borde exterior en temporada alta.",
     "Des barrages protègent les plages hôtelières de Punta Cana et Bávaro, avec un navire collecteur actif en pleine saison."),
    ("MX", 7.8, 11, "coast-mexico.jpg",
     "Installations along the Riviera Maya, from Playa del Carmen to Tulum, keep swimming areas open through the summer arrivals.",
     "Instalaciones a lo largo de la Riviera Maya, de Playa del Carmen a Tulum, mantienen abiertas las zonas de baño durante los arribos de verano.",
     "Des installations le long de la Riviera Maya, de Playa del Carmen à Tulum, gardent les zones de baignade ouvertes pendant les arrivées estivales."),
    ("MQ", 4.2, 7, "coast-martinique.jpg",
     "Sainte-Anne and Le François use mesh booms and a shared collector vessel for the Atlantic-facing bays.",
     "Sainte-Anne y Le François utilizan barreras de malla y un buque recolector compartido para las bahías del lado atlántico.",
     "Sainte-Anne et Le François utilisent des barrages en filet et un navire collecteur partagé pour les baies côté Atlantique."),
    ("GP", 3.6, 6, "coast-guadeloupe.jpg",
     "Marina entrances and beaches in Sainte-Anne and Le Moule are protected, with monitoring buoys giving early warning.",
     "Las entradas de las marinas y las playas de Sainte-Anne y Le Moule están protegidas, con boyas de monitoreo que dan alerta temprana.",
     "Les entrées de marinas et les plages de Sainte-Anne et du Moule sont protégées, avec des bouées de surveillance pour l'alerte précoce."),
    ("BB", 2.4, 4, "coast-barbados.jpg",
     "The east coast near Bathsheba has a seasonal boom line that is installed before the first large arrivals.",
     "La costa este cerca de Bathsheba cuenta con una línea de barreras estacional instalada antes de los primeros grandes arribos.",
     "La côte est près de Bathsheba dispose d'une ligne de barrages saisonnière installée avant les premières grandes arrivées."),
    ("JM", 2.1, 5, "coast-jamaica.jpg",
     "Monitoring buoys off Port Antonio report sargassum movement, and booms protect two public beaches.",
     "Boyas de monitoreo frente a Port Antonio informan el movimiento del sargazo, y las barreras protegen dos playas públicas.",
     "Des bouées de surveillance au large de Port Antonio suivent les sargasses, et des barrages protègent deux plages publiques."),
    ("PR", 1.9, 3, None,
     "A pilot installation near Fajardo protects the marina and the nearby ferry pier.",
     "Una instalación piloto cerca de Fajardo protege la marina y el muelle de ferris cercano.",
     "Une installation pilote près de Fajardo protège la marina et l'embarcadère du ferry voisin."),
    ("TC", 1.5, 2, None,
     "Grace Bay in Providenciales uses a short boom line during the heaviest weeks of the season.",
     "Grace Bay en Providenciales utiliza una línea corta de barreras durante las semanas más intensas de la temporada.",
     "Grace Bay à Providenciales utilise une courte ligne de barrages pendant les semaines les plus chargées de la saison."),
    ("BZ", 1.2, 2, None,
     "Ambergris Caye has a boom line in front of the main beach of San Pedro.",
     "Cayo Ambergris cuenta con una línea de barreras frente a la playa principal de San Pedro.",
     "Ambergris Caye dispose d'une ligne de barrages devant la plage principale de San Pedro."),
    ("AG", 1.0, 2, None,
     "Long Bay on Antigua is protected by a boom line maintained with the local hotel association.",
     "Long Bay en Antigua está protegida por una línea de barreras mantenida con la asociación hotelera local.",
     "Long Bay à Antigua est protégée par une ligne de barrages entretenue avec l'association hôtelière locale."),
    ("KN", 0.8, 1, None,
     "A seasonal installation protects the Atlantic side of Frigate Bay on Saint Kitts.",
     "Una instalación estacional protege el lado atlántico de Frigate Bay en San Cristóbal.",
     "Une installation saisonnière protège le côté Atlantique de Frigate Bay à Saint-Christophe."),
]

# km installed before the platform was used, kept as one reference adjustment
EARLIER_KILOMETERS = 42

NEWS = [
    # title en/es/fr, text en/es/fr, images
    (("Sargassum season 2026: what to expect",
      "Temporada de sargazo 2026: qué esperar",
      "Saison des sargasses 2026 : à quoi s'attendre"),
     ("Satellite data shows a large belt forming in the central Atlantic again this year. Arrivals usually start in April and peak between June and August. "
      "We recommend that hotels and marinas check their boom lines and anchoring before the end of March, so that installations are ready before the first large arrivals.",
      "Los datos satelitales muestran que este año vuelve a formarse un gran cinturón en el Atlántico central. Los arribos suelen comenzar en abril y alcanzan su punto máximo entre junio y agosto. "
      "Recomendamos a hoteles y marinas revisar sus líneas de barreras y anclajes antes de finales de marzo, para que las instalaciones estén listas antes de los primeros grandes arribos.",
      "Les données satellites montrent qu'une grande ceinture se forme à nouveau cette année dans l'Atlantique central. Les arrivées commencent généralement en avril et culminent entre juin et août. "
      "Nous recommandons aux hôtels et aux marinas de vérifier leurs lignes de barrages et leurs ancrages avant la fin mars, afin que les installations soient prêtes avant les premières grandes arrivées."),
     ["sargassum-mat-from-above.jpg"]),
    (("Punta Cana hotels extend their boom line to 4.5 km",
      "Los hoteles de Punta Cana amplían su línea de barreras a 4,5 km",
      "Les hôtels de Punta Cana prolongent leur ligne de barrages à 4,5 km"),
     ("Five hotels in Bávaro have joined the shared installation, which now covers 4.5 km of beach. "
      "The line keeps the sargassum offshore, where a collector vessel removes it before it can reach the sand. Guests have had open beaches through the whole of the last season.",
      "Cinco hoteles de Bávaro se han sumado a la instalación compartida, que ahora cubre 4,5 km de playa. "
      "La línea mantiene el sargazo mar adentro, donde un buque recolector lo retira antes de que llegue a la arena. Los huéspedes han tenido playas abiertas durante toda la última temporada.",
      "Cinq hôtels de Bávaro ont rejoint l'installation partagée, qui couvre désormais 4,5 km de plage. "
      "La ligne retient les sargasses au large, où un navire collecteur les retire avant qu'elles n'atteignent le sable. Les clients ont profité de plages ouvertes pendant toute la dernière saison."),
     ["boom-aerial-punta-cana.jpg", "clean-beach-behind-boom.jpg"]),
    (("New collector vessel starts work in Martinique",
      "Un nuevo buque recolector comienza a trabajar en Martinica",
      "Un nouveau navire collecteur entre en service en Martinique"),
     ("A new collector vessel now works along the boom lines of Sainte-Anne and Le François. "
      "It can lift up to 40 tonnes of sargassum a day and brings it to shore for composting, instead of letting it rot on the beach.",
      "Un nuevo buque recolector trabaja ahora a lo largo de las líneas de barreras de Sainte-Anne y Le François. "
      "Puede recoger hasta 40 toneladas de sargazo al día y lo lleva a tierra para compostaje, en lugar de dejar que se pudra en la playa.",
      "Un nouveau navire collecteur travaille désormais le long des lignes de barrages de Sainte-Anne et du François. "
      "Il peut ramasser jusqu'à 40 tonnes de sargasses par jour et les ramène à terre pour le compostage, au lieu de les laisser pourrir sur la plage."),
     ["collector-vessel-at-work.jpg"]),
    (("Monitoring buoys now warn before the sargassum arrives",
      "Las boyas de monitoreo ahora avisan antes de que llegue el sargazo",
      "Les bouées de surveillance préviennent désormais avant l'arrivée des sargasses"),
     ("Monitoring buoys off Jamaica and Guadeloupe report when large mats are moving towards the coast. "
      "Teams get a warning up to two days ahead, which gives them time to check the booms and plan the work of the collector vessels.",
      "Las boyas de monitoreo frente a Jamaica y Guadalupe informan cuando grandes masas se dirigen hacia la costa. "
      "Los equipos reciben un aviso con hasta dos días de antelación, lo que les da tiempo para revisar las barreras y planificar el trabajo de los buques recolectores.",
      "Les bouées de surveillance au large de la Jamaïque et de la Guadeloupe signalent quand de grands radeaux se dirigent vers la côte. "
      "Les équipes sont prévenues jusqu'à deux jours à l'avance, ce qui leur laisse le temps de vérifier les barrages et de planifier le travail des navires collecteurs."),
     ["monitoring-buoy-offshore.jpg"]),
    (("Guadeloupe marina keeps its entrance clear all season",
      "Una marina de Guadalupe mantiene su entrada despejada toda la temporada",
      "Une marina de Guadeloupe garde son entrée dégagée toute la saison"),
     ("The marina in Sainte-Anne had to close its entrance several times in previous seasons. "
      "Since the boom line was installed, boats have been able to come and go every day, and the water inside the marina has stayed clean.",
      "La marina de Sainte-Anne tuvo que cerrar su entrada varias veces en temporadas anteriores. "
      "Desde que se instaló la línea de barreras, los barcos han podido entrar y salir todos los días, y el agua dentro de la marina se ha mantenido limpia.",
      "La marina de Sainte-Anne a dû fermer son entrée plusieurs fois les saisons précédentes. "
      "Depuis l'installation de la ligne de barrages, les bateaux peuvent entrer et sortir chaque jour, et l'eau de la marina est restée propre."),
     ["marina-entrance-protected.jpg"]),
    (("Training day for local crews in Quintana Roo",
      "Jornada de capacitación para equipos locales en Quintana Roo",
      "Journée de formation pour les équipes locales au Quintana Roo"),
     ("Twenty people from local maintenance crews took part in a training day in Playa del Carmen. "
      "They practised installing a boom section, checking the anchors and replacing damaged floats, so that small repairs can be done on site without waiting for outside help.",
      "Veinte personas de los equipos de mantenimiento locales participaron en una jornada de capacitación en Playa del Carmen. "
      "Practicaron la instalación de un tramo de barrera, la revisión de los anclajes y el cambio de flotadores dañados, para que las reparaciones pequeñas se hagan en el lugar sin esperar ayuda externa.",
      "Vingt personnes des équipes d'entretien locales ont participé à une journée de formation à Playa del Carmen. "
      "Elles se sont exercées à installer une section de barrage, à vérifier les ancrages et à remplacer les flotteurs abîmés, afin que les petites réparations puissent se faire sur place sans attendre une aide extérieure."),
     ["crew-deploying-boom.jpg"]),
]

MEDIA = [
    # file, technologies, title en/es/fr, description en/es/fr (or None)
    ("boom-aerial-punta-cana.jpg", ["mesh-boom-hd"],
     ("Boom line at Bávaro beach", "Línea de barreras en la playa de Bávaro", "Ligne de barrages à la plage de Bávaro"),
     ("Aerial view: the sargassum stays outside the line and the beach behind it stays clean.",
      "Vista aérea: el sargazo queda fuera de la línea y la playa detrás de ella se mantiene limpia.",
      "Vue aérienne : les sargasses restent à l'extérieur de la ligne et la plage derrière reste propre.")),
    ("boom-aerial-holding-mat.jpg", ["mesh-boom-hd", "sargassum-collector"],
     ("Boom holding a large mat", "Barrera conteniendo una gran masa", "Barrage retenant un grand radeau"),
     ("Peak season: the boom holds the mat until the collector vessels arrive.",
      "Temporada alta: la barrera contiene la masa hasta que llegan los buques recolectores.",
      "Pleine saison : le barrage retient le radeau jusqu'à l'arrivée des navires collecteurs.")),
    ("boom-aerial-light-season.jpg", ["mesh-boom-hd"],
     ("Boom line in a light season", "Línea de barreras en una temporada ligera", "Ligne de barrages en saison calme"),
     None),
    ("collector-vessel-at-work.jpg", ["sargassum-collector"],
     ("Collector vessel at work", "Buque recolector en operación", "Navire collecteur au travail"),
     ("The vessel lifts sargassum from along the boom and brings it to shore.",
      "El buque recoge el sargazo a lo largo de la barrera y lo lleva a tierra.",
      "Le navire ramasse les sargasses le long du barrage et les ramène à terre.")),
    ("monitoring-buoy-offshore.jpg", ["monitoring-buoy"],
     ("Monitoring buoy offshore", "Boya de monitoreo mar adentro", "Bouée de surveillance au large"),
     ("Solar-powered buoy that reports approaching sargassum.",
      "Boya solar que informa la llegada del sargazo.",
      "Bouée solaire qui signale l'arrivée des sargasses.")),
    ("clean-beach-behind-boom.jpg", ["mesh-boom-hd"],
     ("Clean beach behind the boom", "Playa limpia detrás de la barrera", "Plage propre derrière le barrage"),
     None),
    ("beach-before-installation.jpg", ["mesh-boom-hd"],
     ("Beach before the installation", "Playa antes de la instalación", "Plage avant l'installation"),
     ("The same coastline before the boom line was installed.",
      "La misma costa antes de instalar la línea de barreras.",
      "La même côte avant l'installation de la ligne de barrages.")),
    ("marina-entrance-protected.jpg", ["mesh-boom-hd"],
     ("Protected marina entrance", "Entrada de marina protegida", "Entrée de marina protégée"),
     None),
    ("sargassum-mat-from-above.jpg", ["monitoring-buoy"],
     ("Sargassum mats from above", "Masas de sargazo desde el aire", "Radeaux de sargasses vus du ciel"),
     ("Large mats drifting towards the coast at the start of the season.",
      "Grandes masas derivando hacia la costa al inicio de la temporada.",
      "De grands radeaux dérivant vers la côte en début de saison.")),
    ("boom-at-sunset.jpg", ["mesh-boom-hd"],
     ("Boom line at sunset", "Línea de barreras al atardecer", "Ligne de barrages au coucher du soleil"),
     None),
]

# Left open so the review flow can be shown in the demo.
PENDING_NEWS = (("Ambergris Caye installation completed",
                 "Instalación completada en Cayo Ambergris",
                 "Installation terminée à Ambergris Caye"),
                ("The boom line in front of the main beach of San Pedro is now complete. It was installed together with the local tourism board and will be checked every two weeks during the season.",
                 "La línea de barreras frente a la playa principal de San Pedro ya está completa. Se instaló junto con la oficina de turismo local y se revisará cada dos semanas durante la temporada.",
                 "La ligne de barrages devant la plage principale de San Pedro est terminée. Elle a été installée avec l'office de tourisme local et sera vérifiée toutes les deux semaines pendant la saison."),
                ["boom-aerial-light-season.jpg"])

RETURNED_NEWS = (("Barbados east coast update",
                  "Actualización de la costa este de Barbados",
                  "Point sur la côte est de la Barbade"),
                 ("The east coast line was checked after the storm last week. Two floats were replaced.",
                  "La línea de la costa este se revisó después de la tormenta de la semana pasada. Se cambiaron dos flotadores.",
                  "La ligne de la côte est a été vérifiée après la tempête de la semaine dernière. Deux flotteurs ont été remplacés."),
                 [])

PENDING_MEDIA = ("crew-deploying-boom.jpg", ["mesh-boom-hd"],
                 ("Crew installing a new boom section", "Equipo instalando un nuevo tramo de barrera", "Équipe installant une nouvelle section de barrage"),
                 ("Local crew in Playa del Carmen during the training day.",
                  "Equipo local en Playa del Carmen durante la jornada de capacitación.",
                  "Équipe locale à Playa del Carmen pendant la journée de formation."))

PENDING_COUNTRY = ("LC", 1.4, 2,
                   "A new boom line protects the bay of Vieux Fort, installed with the support of the national maritime authority.",
                   "Una nueva línea de barreras protege la bahía de Vieux Fort, instalada con el apoyo de la autoridad marítima nacional.",
                   "Une nouvelle ligne de barrages protège la baie de Vieux Fort, installée avec le soutien de l'autorité maritime nationale.")


# ------------------------------------------------------------------ submit helpers

def submit_news(user, item):
    (titles, bodies, files) = item
    fields = texts("Title", *titles) + texts("Text", *bodies)
    return call("POST", "/api/news", user, fields, [("Files", img(f)) for f in files])


def submit_media(user, item):
    file, techs, titles, descriptions = item
    fields = texts("Title", *titles) + [("TechnologyTypes", t) for t in techs]
    if descriptions:
        fields += texts("Description", *descriptions)
    return call("POST", "/api/media", user, fields, [("File", img(file))])


def submit_country(user, country_ids, code, km, devices, photo, en, es, fr):
    fields = [("KilometersOfMesh", str(km)), ("NumberOfDevices", str(devices)), ("KeepPhoto", "false")]
    fields += texts("Info", en, es, fr)
    files = [("Photo", img(photo))] if photo else []
    return call("PUT", f"/api/countries/{country_ids[code]}", user, fields, files)


def main():
    if call("GET", "/api/news", MAIN_ADMIN) or call("GET", "/api/media", MAIN_ADMIN):
        raise SystemExit("The database already has news or media. Run reset_content.sql first.")

    country_ids = {c["countryCode"]: c["id"] for c in call("GET", "/api/countries", MAIN_ADMIN)}

    for i, (code, km, devices, photo, en, es, fr) in enumerate(COUNTRIES):
        approve(submit_country(STAFF_ONE if i % 2 == 0 else STAFF_TWO, country_ids, code, km, devices, photo, en, es, fr))
    print(f"countries: {len(COUNTRIES)} published")

    approve(call("POST", "/api/reference/adjustments", STAFF_ONE, body={"Direction": "Add", "Kilometers": EARLIER_KILOMETERS}))
    print(f"totals: +{EARLIER_KILOMETERS} km published")

    for i, item in enumerate(NEWS):
        approve(submit_news(STAFF_ONE if i % 2 == 0 else STAFF_TWO, item))
    print(f"news: {len(NEWS)} published")

    for i, item in enumerate(MEDIA):
        approve(submit_media(STAFF_TWO if i % 2 == 0 else STAFF_ONE, item))
    print(f"media: {len(MEDIA)} published")

    submit_news(STAFF_ONE, PENDING_NEWS)
    submit_media(STAFF_TWO, PENDING_MEDIA)
    code, km, devices, en, es, fr = PENDING_COUNTRY
    submit_country(STAFF_ONE, country_ids, code, km, devices, None, en, es, fr)
    returned = submit_news(STAFF_TWO, RETURNED_NEWS)
    call("POST", f"/api/change-requests/{returned['id']}/return", MAIN_ADMIN)
    print("review: 3 requests waiting, 1 returned for correction")


if __name__ == "__main__":
    main()
