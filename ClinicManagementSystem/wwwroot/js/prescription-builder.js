(function () {
  const body = document.getElementById("prescriptionBody");
  const addButton = document.getElementById("addPrescriptionRow");
  const template = document.getElementById("prescriptionRowTemplate");
  if (!body || !addButton || !template) {
    return;
  }

  const emptyRow = document.getElementById("prescriptionEmptyRow");

  function formatMoney(value) {
    return "$" + (Number.isFinite(value) ? value : 0).toFixed(2);
  }

  function updateRow(row) {
    const select = row.querySelector(".prescription-medicine");
    const quantityInput = row.querySelector(".prescription-quantity");
    const unitPriceElement = row.querySelector(".prescription-unit-price");
    const subtotalElement = row.querySelector(".prescription-subtotal");
    const stockHint = row.querySelector(".prescription-stock-hint");
    const option = select && select.selectedIndex >= 0 ? select.options[select.selectedIndex] : null;
    const hasMedicine = Boolean(select && select.value);
    const unitPrice = hasMedicine ? parseFloat(option.dataset.price || "0") : 0;
    const stock = hasMedicine ? parseInt(option.dataset.stock || "0", 10) : 0;
    let quantity = quantityInput ? parseInt(quantityInput.value, 10) : 0;

    if (!Number.isFinite(quantity) || quantity < 0) {
      quantity = 0;
    }

    const subtotal = unitPrice * quantity;

    if (unitPriceElement) {
      unitPriceElement.textContent = formatMoney(unitPrice);
    }
    if (subtotalElement) {
      subtotalElement.textContent = formatMoney(subtotal);
    }
    if (stockHint) {
      if (!hasMedicine) {
        stockHint.textContent = "";
        stockHint.classList.remove("text-danger");
      } else if (stock <= 0) {
        stockHint.textContent = "Out of stock";
        stockHint.classList.add("text-danger");
      } else {
        stockHint.textContent = "Stock: " + stock;
        stockHint.classList.toggle("text-danger", quantity > stock);
      }
    }

    return Number.isFinite(subtotal) ? subtotal : 0;
  }

  function refresh() {
    const rows = body.querySelectorAll(".prescription-row");
    if (emptyRow) {
      emptyRow.classList.toggle("d-none", rows.length > 0);
    }

    let total = 0;
    rows.forEach(function (row) {
      total += updateRow(row);
    });

    document.querySelectorAll(".js-prescription-total").forEach(function (element) {
      element.textContent = formatMoney(total);
    });
  }

  function reindex() {
    body.querySelectorAll(".prescription-row").forEach(function (row, index) {
      row.querySelectorAll("[name]").forEach(function (field) {
        field.name = field.name.replace(/Prescriptions\[[^\]]+\]/, "Prescriptions[" + index + "]");
      });
    });
  }

  function addRow() {
    const fragment = template.content.cloneNode(true);
    const row = fragment.querySelector(".prescription-row");
    if (!row) {
      return;
    }

    body.appendChild(fragment);
    reindex();
    refresh();
  }

  addButton.addEventListener("click", addRow);

  body.addEventListener("change", function (event) {
    if (event.target.matches(".prescription-medicine")) {
      refresh();
    }
  });

  body.addEventListener("input", function (event) {
    if (event.target.matches(".prescription-quantity")) {
      refresh();
    }
  });

  body.addEventListener("click", function (event) {
    const removeButton = event.target.closest(".js-remove-prescription");
    if (!removeButton) {
      return;
    }

    const row = removeButton.closest(".prescription-row");
    if (!row) {
      return;
    }

    row.remove();
    reindex();
    refresh();
  });

  refresh();
})();
