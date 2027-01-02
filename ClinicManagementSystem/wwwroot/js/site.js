(function () {
  const wrapper = document.querySelector(".app-wrapper");
  const toggle = document.getElementById("sidebarCollapseToggle");
  if (!wrapper || !toggle) {
    return;
  }

  const storageKey = "cms-sidebar-collapsed";

  function applyCollapsed(collapsed) {
    wrapper.classList.toggle("sidebar-collapsed", collapsed);
    toggle.setAttribute("aria-expanded", String(!collapsed));
    toggle.setAttribute("title", collapsed ? "Expand sidebar" : "Collapse sidebar");
    toggle.setAttribute("aria-label", collapsed ? "Expand sidebar" : "Collapse sidebar");
    const icon = toggle.querySelector("i");
    if (icon) {
      icon.className = collapsed ? "bi bi-layout-sidebar" : "bi bi-layout-sidebar-inset";
    }
  }

  let collapsed = false;
  try {
    collapsed = localStorage.getItem(storageKey) === "true";
  } catch {
    collapsed = false;
  }

  applyCollapsed(collapsed);

  toggle.addEventListener("click", function () {
    collapsed = !wrapper.classList.contains("sidebar-collapsed");
    applyCollapsed(collapsed);
    try {
      localStorage.setItem(storageKey, String(collapsed));
    } catch {
      // Ignore storage errors; collapse state still applies for this page.
    }
  });
})();

(function () {
  const forms = document.querySelectorAll("form[data-confirm]");
  const modalElement = document.getElementById("confirmModal");
  if (!forms.length || !modalElement || typeof bootstrap === "undefined") {
    return;
  }

  const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
  const titleElement = document.getElementById("confirmModalLabel");
  const messageElement = document.getElementById("confirmModalMessage");
  const iconElement = document.getElementById("confirmModalIcon");
  const confirmButton = document.getElementById("confirmModalOk");
  const defaultIconSrc = iconElement ? iconElement.getAttribute("src") : "";
  let pendingForm = null;

  forms.forEach(function (form) {
    form.addEventListener("submit", function (event) {
      if (form.dataset.confirmed === "true") {
        return;
      }

      event.preventDefault();
      pendingForm = form;

      if (titleElement) {
        titleElement.textContent = form.dataset.confirmTitle || "Confirm Delete";
      }
      if (messageElement) {
        messageElement.textContent = form.dataset.confirm || "Are you sure you want to delete this record?";
      }
      if (confirmButton) {
        confirmButton.textContent = form.dataset.confirmButton || "Delete";
        confirmButton.classList.toggle("btn-danger", form.dataset.confirmStyle !== "primary");
        confirmButton.classList.toggle("btn-primary", form.dataset.confirmStyle === "primary");
      }
      if (iconElement) {
        const hideIcon = form.dataset.confirmHideIcon === "true";
        iconElement.style.display = hideIcon ? "none" : "";
        if (!hideIcon) {
          iconElement.src = form.dataset.confirmIcon || defaultIconSrc;
        }
      }
      modal.show();
    });
  });

  if (confirmButton) {
    confirmButton.addEventListener("click", function () {
      if (!pendingForm) {
        return;
      }

      const form = pendingForm;
      pendingForm = null;
      modal.hide();
      form.dataset.confirmed = "true";

      if (typeof form.requestSubmit === "function") {
        form.requestSubmit();
      } else {
        form.submit();
      }
    });
  }

  modalElement.addEventListener("hidden.bs.modal", function () {
    pendingForm = null;
  });
})();

(function () {
  const alerts = document.querySelectorAll(".app-alert");
  alerts.forEach(function (alert) {
    const timeout = window.setTimeout(function () {
      dismissAlert(alert);
    }, 4000);

    alert.querySelectorAll('[data-bs-dismiss="alert"]').forEach(function (button) {
      button.addEventListener("click", function () {
        window.clearTimeout(timeout);
      });
    });
  });

  function dismissAlert(alert) {
    if (!alert.isConnected || alert.classList.contains("app-alert-hiding")) {
      return;
    }

    alert.classList.add("app-alert-hiding");
    alert.addEventListener("animationend", function () {
      alert.remove();
    }, { once: true });
    window.setTimeout(function () {
      alert.remove();
    }, 400);
  }
})();

(function () {
  const selects = document.querySelectorAll("select[data-auto-submit]");
  selects.forEach(function (select) {
    select.addEventListener("change", function () {
      if (select.form) {
        select.form.submit();
      }
    });
  });
})();

(function () {
  const forms = document.querySelectorAll("form[data-submit-once]");
  forms.forEach(function (form) {
    form.addEventListener("submit", function (event) {
      const button = form.querySelector('button[type="submit"]');
      if (!button) {
        return;
      }

      setTimeout(function () {
        if (event.defaultPrevented) {
          return;
        }
        button.disabled = true;
        button.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Saving...';
      }, 0);
    });
  });
})();
