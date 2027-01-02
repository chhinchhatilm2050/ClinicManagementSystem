(function () {
  const panel = document.getElementById("appointmentSlots");
  if (!panel) {
    return;
  }

  const doctorSelect = document.getElementById("DoctorId");
  const dateInput = document.getElementById("AppointmentDate");
  const durationSelect = document.getElementById("DurationMinutes");
  const grid = document.getElementById("appointmentSlotsGrid");
  const statusEl = document.getElementById("appointmentSlotsStatus");
  const bookedEl = document.getElementById("appointmentSlotsBooked");
  const messageEl = document.getElementById("appointmentSlotsMessage");

  if (!doctorSelect || !dateInput || !durationSelect || !grid || !statusEl || !bookedEl || !messageEl) {
    return;
  }

  const DAY_START_MINUTES = 8 * 60;
  const DAY_END_MINUTES = 17 * 60;
  const slotsUrl = panel.dataset.slotsUrl || "/Appointment/GetBookedSlots";
  const excludeId = panel.dataset.excludeId || "";

  let requestSequence = 0;
  let loadedKey = "";
  let bookedSlots = [];

  function pad(value) {
    return String(value).padStart(2, "0");
  }

  function parseLocalDateTime(value) {
    if (!value) {
      return null;
    }

    const match = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2}))?)?/.exec(value);
    if (!match) {
      return null;
    }

    return new Date(
      Number(match[1]),
      Number(match[2]) - 1,
      Number(match[3]),
      Number(match[4] || 0),
      Number(match[5] || 0),
      Number(match[6] || 0)
    );
  }

  function formatTime(date) {
    const hours = date.getHours();
    const displayHours = hours % 12 || 12;
    return `${pad(displayHours)}:${pad(date.getMinutes())} ${hours >= 12 ? "PM" : "AM"}`;
  }

  function formatInputValue(date) {
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }

  function getDateValue() {
    return dateInput.value ? dateInput.value.slice(0, 10) : "";
  }

  function setStatus(text, state) {
    statusEl.textContent = text;
    statusEl.classList.remove("is-loading", "is-ready", "is-empty", "is-error");
    if (state) {
      statusEl.classList.add(state);
    }
  }

  function setMessage(text, isWarning) {
    messageEl.textContent = text;
    messageEl.classList.toggle("is-warning", Boolean(isWarning));
  }

  function renderBookedSlots() {
    bookedEl.replaceChildren();

    if (!bookedSlots.length) {
      const empty = document.createElement("span");
      empty.className = "appointment-slots-empty";
      const icon = document.createElement("i");
      icon.className = "bi bi-check-circle";
      empty.append(icon, document.createTextNode(" No booked slots on this date."));
      bookedEl.appendChild(empty);
      return;
    }

    const label = document.createElement("span");
    label.className = "appointment-slots-booked-label";
    label.textContent = "Booked:";
    bookedEl.appendChild(label);

    bookedSlots.forEach(function (slot) {
      const start = parseLocalDateTime(slot.start);
      const end = parseLocalDateTime(slot.end);
      if (!start || !end) {
        return;
      }

      const chip = document.createElement("span");
      chip.className = "appointment-slot-range";
      chip.textContent = `${formatTime(start)} – ${formatTime(end)}`;
      chip.title = `${slot.status || "Scheduled"} appointment`;
      bookedEl.appendChild(chip);
    });
  }

  function renderSlots() {
    const dateValue = getDateValue();
    const parsedDate = parseLocalDateTime(`${dateValue}T00:00`);
    const selected = parseLocalDateTime(dateInput.value);
    const duration = parseInt(durationSelect.value, 10) || 30;

    grid.replaceChildren();

    if (!parsedDate || !dateValue) {
      return;
    }

    const parsedBooked = bookedSlots.map(function (slot) {
      return {
        start: parseLocalDateTime(slot.start),
        end: parseLocalDateTime(slot.end),
        status: slot.status || "Scheduled"
      };
    }).filter(function (slot) {
      return slot.start && slot.end;
    });

    let openCount = 0;
    let selectedConflict = null;
    const selectedEnd = selected ? new Date(selected.getTime() + duration * 60000) : null;

    if (selected && selectedEnd && selected.toDateString() === parsedDate.toDateString()) {
      selectedConflict = parsedBooked.find(function (slot) {
        return selected < slot.end && slot.start < selectedEnd;
      }) || null;
    }

    for (let minutes = DAY_START_MINUTES; minutes + duration <= DAY_END_MINUTES; minutes += duration) {
      const start = new Date(
        parsedDate.getFullYear(),
        parsedDate.getMonth(),
        parsedDate.getDate(),
        Math.floor(minutes / 60),
        minutes % 60,
        0
      );
      const end = new Date(start.getTime() + duration * 60000);
      const conflict = parsedBooked.find(function (slot) {
        return start < slot.end && slot.start < end;
      });
      const isSelected = selected && selected.getTime() === start.getTime();
      const button = document.createElement("button");
      button.type = "button";
      button.className = "appointment-slot";
      button.dataset.value = formatInputValue(start);

      const timeLabel = document.createElement("span");
      timeLabel.textContent = formatTime(start);

      const note = document.createElement("small");

      if (conflict) {
        button.classList.add("is-booked");
        button.disabled = true;
        note.textContent = "Booked";
        button.title = `Booked from ${formatTime(conflict.start)} to ${formatTime(conflict.end)}`;
      } else {
        openCount++;
        button.classList.add("is-open");
        note.textContent = isSelected ? "Selected" : "Available";
        if (isSelected) {
          button.classList.add("is-selected");
          button.setAttribute("aria-pressed", "true");
        } else {
          button.setAttribute("aria-pressed", "false");
        }
        button.title = `Select ${formatTime(start)} to ${formatTime(end)}`;

        button.addEventListener("click", function () {
          dateInput.value = formatInputValue(start);
          refreshSlots();
        });
      }

      button.append(timeLabel, note);
      grid.appendChild(button);
    }

    renderBookedSlots();

    if (!openCount) {
      setStatus("All slots booked", "is-empty");
    } else if (!bookedSlots.length) {
      setStatus("All slots open", "is-ready");
    } else {
      setStatus(`${openCount} open · ${bookedSlots.length} booked`, "is-ready");
    }

    if (selectedConflict) {
      setMessage(
        `The selected time overlaps a booked appointment from ${formatTime(selectedConflict.start)} to ${formatTime(selectedConflict.end)}. Choose an open slot or change the duration.`,
        true
      );
    } else if (selected && selected.toDateString() === parsedDate.toDateString()) {
      setMessage(`Selected ${formatTime(selected)} for ${duration} minutes. Click an open slot to change the time.`, false);
    } else {
      setMessage("Clinic hours: 08:00–17:00. Click an open slot to fill the appointment time.", false);
    }
  }

  async function loadBookedSlots(doctorId, dateValue, key) {
    const requestId = ++requestSequence;

    setStatus("Checking availability...", "is-loading");
    setMessage("Loading booked slots...", false);
    grid.replaceChildren();
    bookedEl.replaceChildren();

    try {
      const params = new URLSearchParams({ doctorId: doctorId, date: dateValue });
      if (excludeId) {
        params.set("excludeId", excludeId);
      }

      const response = await fetch(`${slotsUrl}?${params.toString()}`, {
        headers: { Accept: "application/json" }
      });

      if (!response.ok) {
        let errorMessage = "Could not load time slots.";
        try {
          const errorBody = await response.json();
          if (errorBody && errorBody.error) {
            errorMessage = errorBody.error;
          }
        } catch {
          // Ignore invalid error payloads and keep the default message.
        }
        throw new Error(errorMessage);
      }

      const data = await response.json();
      if (requestId !== requestSequence) {
        return;
      }

      bookedSlots = Array.isArray(data.bookedSlots) ? data.bookedSlots : [];
      loadedKey = key;
      renderSlots();
    } catch (error) {
      if (requestId !== requestSequence) {
        return;
      }

      bookedSlots = [];
      loadedKey = "";
      grid.replaceChildren();
      bookedEl.replaceChildren();
      setStatus("Unavailable", "is-error");
      setMessage(error && error.message ? error.message : "Could not load time slots. You can still enter a time manually.", true);
    }
  }

  function refreshSlots() {
    const doctorId = doctorSelect.value;
    const dateValue = getDateValue();

    if (!doctorId || !dateValue) {
      requestSequence++;
      bookedSlots = [];
      loadedKey = "";
      grid.replaceChildren();
      bookedEl.replaceChildren();
      setStatus("Select doctor and date", "is-empty");
      setMessage("Choose a doctor and date to see open and booked slots.", false);
      return;
    }

    const key = `${doctorId}|${dateValue}|${excludeId}`;
    if (loadedKey !== key) {
      loadBookedSlots(doctorId, dateValue, key);
      return;
    }

    renderSlots();
  }

  doctorSelect.addEventListener("change", refreshSlots);
  dateInput.addEventListener("change", refreshSlots);
  durationSelect.addEventListener("change", refreshSlots);

  refreshSlots();
})();
