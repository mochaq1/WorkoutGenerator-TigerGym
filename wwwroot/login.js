const form = document.getElementById("profileForm");
const statusEl = document.getElementById("formStatus");

form.addEventListener("submit", async (e) => {
  e.preventDefault();
  statusEl.textContent = "";

  const name = document.getElementById("name").value.trim();
  const gender = document.getElementById("gender").value;
  const ageRaw = document.getElementById("age").value.trim();
  const difficulty = document.getElementById("difficulty").value;
  const focus = document.getElementById("focus").value;
  const injuriesRaw = document.getElementById("injuries").value.trim();

  if (!/^\d+$/.test(ageRaw)) {
    statusEl.textContent = "Age must contain numbers only.";
    return;
  }

  const age = Number(ageRaw);
  if (age < 10 || age > 120) {
    statusEl.textContent = "Age must be between 10 and 120.";
    return;
  }

  if (name.length < 2) {
    statusEl.textContent = "Enter a valid name.";
    return;
  }

  if (!gender || !difficulty || !focus) {
    statusEl.textContent = "Select all required fields.";
    return;
  }

  const injuries = injuriesRaw === "" ? "None" : injuriesRaw;

  const payload = { name, age, gender, injuries, difficulty, focus };

  statusEl.textContent = "Saving...";

  try {
    const res = await fetch("/api/people", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });

    const data = await res.json().catch(() => ({}));

    if (!res.ok) {
      statusEl.textContent = data.message || "Error saving data.";
      return;
    }

    const params = new URLSearchParams({
      level: String(data.level ?? ""),
      name: data.name ?? name
    });

    window.location.href = `results.html?${params.toString()}`;
  } catch {
    statusEl.textContent = "Connection error.";
  }
});