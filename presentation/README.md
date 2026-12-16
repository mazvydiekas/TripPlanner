# TripPlanner

## About

**TripPlanner** is a web application that helps users plan trips. It combines data from several external travel APIs with an AI agent to generate personalized itineraries. It's built with a React frontend and a .NET backend. The project was build by *Mažvydas Peleckas (138093), mazvydas.peleckas@ua.pt.*

## How to Run

On the day of the presentation the app will be **live on the internet**. You can try it in a browser without installing anything:

**https://tripplanner.tail3e2db2.ts.net**

**How it is hosted**

- The app runs on my own **Raspberry Pi** at home. Docker runs the full app (React frontend + .NET API) and the PostgreSQL database.
- It is made public through **Tailscale Funnel**. Tailscale opens a secure tunnel from the Pi to the internet and gives the app a public HTTPS address. No router setup or port forwarding is needed.

```
Browser ──HTTPS──▶ Tailscale Funnel ──tunnel──▶ Raspberry Pi (Docker: app + PostgreSQL)
```