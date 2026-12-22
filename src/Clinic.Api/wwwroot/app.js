const day = "2027-03-12";
const asOf = `${day}T08:00`;
const open = 8 * 60;
const close = 13 * 60;
const scale = 600 / (close - open);

const hours = document.querySelector("#hours");
const columns = document.querySelector("#columns");
const vet = document.querySelector("#vet");
const start = document.querySelector("#start");
const result = document.querySelector("#result");

for (let minute = open; minute <= close; minute += 30) {
  const mark = document.createElement("div");
  mark.className = "hour";
  mark.style.top = `${(minute - open) * scale}px`;
  mark.textContent = label(minute);
  hours.append(mark);
}

for (let minute = 7 * 60 + 30; minute <= 12 * 60 + 30; minute += 15) {
  const option = document.createElement("option");
  option.value = `${day}T${label(minute)}`;
  option.textContent = label(minute);
  if (minute === 10 * 60 + 30) option.selected = true;
  start.append(option);
}

document.querySelector("#booking").addEventListener("submit", async (event) => {
  event.preventDefault();
  const body = Object.fromEntries(new FormData(event.currentTarget));
  body.durationMinutes = Number(body.durationMinutes);
  const response = await fetch(`/api/appointments?asOf=${asOf}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
  const payload = await response.json();
  result.className = response.ok ? "ok" : "error";
  result.textContent = response.ok
    ? `Zarezerwowano: ${payload.petName}, ${payload.start.slice(11, 16)}-${payload.end.slice(11, 16)}.`
    : payload.title;
  if (response.ok) event.currentTarget.reset();
  await load();
});

load();

async function load() {
  const [vets, visits] = await Promise.all([
    fetch("/api/vets").then((response) => response.json()),
    fetch(`/api/appointments?date=${day}`).then((response) => response.json())
  ]);
  if (!vet.options.length) {
    for (const item of vets) vet.add(new Option(`${item.name} (${item.code})`, item.code));
  }

  columns.replaceChildren();
  for (const person of vets) {
    const column = document.createElement("div");
    column.className = "column";
    const title = document.createElement("h3");
    title.textContent = person.name;
    column.append(title);
    const own = visits.filter((visit) => visit.vetCode === person.code);
    for (const visit of own) {
      const card = document.createElement("article");
      const begins = minutes(visit.start);
      const ends = minutes(visit.end);
      const overlaps = own.some((other) => other !== visit && begins < minutes(other.end) && minutes(other.start) < ends);
      card.className = overlaps ? "visit overlap" : "visit";
      card.style.top = `${(begins - open) * scale}px`;
      card.style.height = `${Math.max(28, (ends - begins) * scale)}px`;
      card.innerHTML = `<strong>${visit.petName}</strong><span>${visit.start.slice(11, 16)}-${visit.end.slice(11, 16)}</span>`;
      column.append(card);
    }
    columns.append(column);
  }
}

function minutes(value) {
  const [hour, minute] = value.slice(11, 16).split(":").map(Number);
  return hour * 60 + minute;
}

function label(minute) {
  return `${String(Math.floor(minute / 60)).padStart(2, "0")}:${String(minute % 60).padStart(2, "0")}`;
}
