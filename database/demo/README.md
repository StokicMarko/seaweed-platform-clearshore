# Demo data

Realistic content for demos and testing: 11 countries on the map, 6 news items, 10 media items, a reference adjustment, and a few requests left open to show the review flow (3 waiting for review, 1 returned for correction).

The shared database already has this data loaded. You only need the files.

## See the images (everyone)

Uploaded files live on the machine that runs the data server, not in the database. Copy the stored files into your data server's folder once:

```powershell
New-Item -ItemType Directory -Force data/media-files | Out-Null; Copy-Item database/demo/stored-files/* data/media-files/
```

Run it from the repository root, then restart the data server if it is running.

## Load it again from scratch

Only when the content may be lost: this empties news, media, requests and the country figures for everyone using the database.

1. Run `reset_content.sql` on the database.
2. Empty `data/media-files/`.
3. Start the data server and the WebApi, then run `python database/demo/seed_demo.py`. It submits everything as staff and approves it as the Main Admin, through the REST API.
4. Run `demo_dates.sql` so the published dates are spread over the past months.
5. Copy `data/media-files/*` into `stored-files/` (replacing what is there) and commit it, so the others get the new files.

| File | What it is |
|---|---|
| `images/` | The source pictures used by the seed script |
| `stored-files/` | The files as stored by the data server for the current shared data |
| `reset_content.sql` | Empties the content, keeps users, countries and technologies |
| `seed_demo.py` | Loads the content through the API (Python standard library only) |
| `demo_dates.sql` | Spreads the published dates over the past months |
