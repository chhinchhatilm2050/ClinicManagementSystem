(function () {
  const appointment = document.getElementById("AppointmentId");
  const patient = document.getElementById("PatientId");
  const medicalRecord = document.getElementById("MedicalRecordId");
  const consultationFee = document.getElementById("ConsultationFee");
  const medicineTotal = document.getElementById("MedicineTotal");
  const discount = document.getElementById("Discount");
  const grandTotal = document.getElementById("GrandTotal");

  if (!consultationFee || !medicineTotal || !discount) {
    return;
  }

  function parseAmount(value) {
    const amount = parseFloat(value);
    return Number.isFinite(amount) && amount > 0 ? amount : 0;
  }

  function formatMoney(value) {
    const safe = Number.isFinite(value) ? value : 0;
    return (safe < 0 ? "-$" : "$") + Math.abs(safe).toFixed(2);
  }

  function refresh() {
    const fee = parseAmount(consultationFee.value);
    const medicines = parseAmount(medicineTotal.value);
    const discountValue = parseAmount(discount.value);
    const grand = fee + medicines - discountValue;

    if (grandTotal) {
      grandTotal.value = grand.toFixed(2);
    }

    document.querySelectorAll(".js-invoice-fee").forEach(function (element) {
      element.textContent = formatMoney(fee);
    });
    document.querySelectorAll(".js-invoice-medicine").forEach(function (element) {
      element.textContent = formatMoney(medicines);
    });
    document.querySelectorAll(".js-invoice-discount").forEach(function (element) {
      element.textContent = formatMoney(discountValue);
    });
    document.querySelectorAll(".js-invoice-grand").forEach(function (element) {
      element.textContent = formatMoney(grand);
    });
  }

  function filterMedicalRecords(clearInvalidSelection) {
    if (!medicalRecord) {
      return;
    }

    const appointmentId = appointment ? appointment.value : "";
    let selectedIsValid = false;

    Array.from(medicalRecord.options).forEach(function (option) {
      if (!option.value) {
        return;
      }

      const matches = !appointmentId || option.dataset.appointmentId === appointmentId;
      option.hidden = !matches;
      option.disabled = !matches;

      if (matches && option.selected) {
        selectedIsValid = true;
      }
    });

    if (clearInvalidSelection && medicalRecord.value && !selectedIsValid) {
      medicalRecord.value = "";
      if (medicineTotal) {
        medicineTotal.value = "0.00";
      }
    }
  }

  if (appointment) {
    appointment.addEventListener("change", function () {
      const option = appointment.options[appointment.selectedIndex];
      if (option && option.value) {
        if (patient) {
          patient.value = option.dataset.patientId || "";
        }
        if (consultationFee) {
          consultationFee.value = parseAmount(option.dataset.consultationFee).toFixed(2);
        }
      }

      filterMedicalRecords(true);
      refresh();
    });
  }

  if (medicalRecord) {
    medicalRecord.addEventListener("change", function () {
      const option = medicalRecord.options[medicalRecord.selectedIndex];
      if (!option || !option.value) {
        if (medicineTotal) {
          medicineTotal.value = "0.00";
        }
        refresh();
        return;
      }

      if (appointment && option.dataset.appointmentId) {
        appointment.value = option.dataset.appointmentId;
        const appointmentOption = appointment.options[appointment.selectedIndex];
        if (appointmentOption && appointmentOption.value) {
          if (patient) {
            patient.value = appointmentOption.dataset.patientId || option.dataset.patientId || "";
          }
          if (consultationFee) {
            consultationFee.value = parseAmount(appointmentOption.dataset.consultationFee).toFixed(2);
          }
        }
      }

      if (patient && option.dataset.patientId) {
        patient.value = option.dataset.patientId;
      }

      if (medicineTotal) {
        medicineTotal.value = parseAmount(option.dataset.medicineTotal).toFixed(2);
      }

      filterMedicalRecords(false);
      refresh();
    });
  }

  [consultationFee, medicineTotal, discount].forEach(function (input) {
    input.addEventListener("input", refresh);
  });

  filterMedicalRecords(false);
  refresh();
})();
