# Running TripPlanner on the Raspberry Pi

Live at **https://tripplanner.tail3e2db2.ts.net**

## How it works

```
Browser (any internet)
   │  https://tripplanner.tail3e2db2.ts.net
   ▼
Tailscale Funnel (HTTPS, tunnel – no router setup)
   ▼
Raspberry Pi 5 ── 127.0.0.1:8080
   └─ Docker (docker-compose.prod.yml)
        ├─ api : ASP.NET API + built React app (wwwroot)
        └─ db  : PostgreSQL 17 (data in a volume)
```

- Pi 5, 4 GB RAM, SD card, Raspberry Pi OS 64-bit (Debian 13), user `zigmas`
- Tailscale machine name `tripplanner`; Tailscale SSH on, key expiry disabled
- Repo cloned to `~/TripPlanner` with a read-only GitHub deploy key (`~/.ssh/github_deploy`)
- Secrets in `~/TripPlanner/.env` (`chmod 600`): `GEOAPIFY_API_KEY`, `OPENROUTESERVICE_API_KEY`, `LLM_API_KEY`, `VITE_CARTO_KEY`, `DB_PASSWORD`
- Containers use `restart: unless-stopped` → they come back by themselves after a reboot

## One-time setup: `dc` alias

```bash
echo "alias dc='docker compose -f ~/TripPlanner/docker-compose.prod.yml'" >> ~/.bashrc
source ~/.bashrc
```

Every `dc ...` below = `docker compose -f ~/TripPlanner/docker-compose.prod.yml ...`

## Connect and update

| What | Command |
|---|---|
| SSH in (from anywhere) | `ssh zigmas@tripplanner` |
| **Deploy latest `main`** | `cd ~/TripPlanner && ./deploy.sh` |
| Which commit is live | `git -C ~/TripPlanner log --oneline -1` |

## Is it running?

| What | Command |
|---|---|
| Container status | `dc ps` |
| API health (on the Pi) | `curl -s localhost:8080/api/health` |
| Health from anywhere | `curl -s https://tripplanner.tail3e2db2.ts.net/api/health` |
| CPU / RAM per container | `docker stats --no-stream` |
| Pi RAM / temperature | `free -h` · `vcgencmd measure_temp` |

## Logs and problems

| What | Command |
|---|---|
| Follow API logs live | `dc logs -f api` (Ctrl+C to exit) |
| Last hour only | `dc logs --since 1h api` |
| Database logs | `dc logs db` |
| Restart the API | `dc restart api` |
| Changed `.env` (normal keys) | `nano ~/TripPlanner/.env` → `dc up -d` |
| Changed `VITE_CARTO_KEY` | `./deploy.sh` (baked in at build time) |

## Disk space (SD card)

| What | Command |
|---|---|
| Free space | `df -h /` |
| What Docker uses | `docker system df` |
| Clean old images | `docker image prune -f` (`deploy.sh` does this) |
| **Clean build cache** | `docker builder prune -f` |

The build cache grows with every deploy – prune it when `df -h /` shows less than ~5 GB free.

## Database

| What | Command |
|---|---|
| SQL shell | `dc exec db psql -U tripplanner` (`\dt` tables, `\q` quit) |
| **Backup** | `dc exec -T db pg_dump -U tripplanner tripplanner \| gzip > ~/backup-$(date +%F).sql.gz` |
| Copy backups to the Mac (run on the Mac) | `scp 'zigmas@tripplanner:backup-*.sql.gz' .` |

## Public access (Tailscale Funnel)

| What | Command |
|---|---|
| What's public now | `tailscale funnel status` |
| Take it offline (app keeps running) | `sudo tailscale funnel --https=443 off` |
| Put it back online | `sudo tailscale funnel --bg 8080` |
| Tailscale devices | `tailscale status` |

## The Pi itself

| What | Command |
|---|---|
| OS updates (~monthly) | `sudo apt update && sudo apt full-upgrade -y` |
| Reboot (app comes back) | `sudo reboot` |
| **Shut down safely** | `sudo poweroff` → unplug when the green light stops blinking |

Never unplug a running Pi – that's how SD cards and the database get corrupted.

