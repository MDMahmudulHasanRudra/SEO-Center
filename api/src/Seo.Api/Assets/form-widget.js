(function () {
  var C = __CONFIG__, W = C.w, me = document.currentScript;
  if (!me) return;
  var send = new URL("send", me.src).href, inline = me.hasAttribute("data-inline");
  var start = me.getAttribute("data-form") === "check" && C.check || !C.contact ? "check" : "contact";

  function el(tag, props, kids) {
    var e = document.createElement(tag);
    for (var k in props) k in e ? (e[k] = props[k]) : e.setAttribute(k, props[k]);
    (kids || []).forEach(function (c) { c && e.appendChild(c); });
    return e;
  }

  var CSS = ":host{all:initial}*{box-sizing:border-box;font:15px/1.45 system-ui,sans-serif}"
    + ".card{background:#fff;color:#111;border:1px solid #ddd;border-radius:14px;padding:16px;max-width:420px;text-align:left}"
    + "h2{font-size:19px;font-weight:600;margin:0 0 4px}p{margin:0 0 10px}label{display:block;margin:0 0 10px}"
    + "input:not([type=checkbox]),textarea{display:block;width:100%;margin-top:3px;padding:9px;border:1px solid #bbb;border-radius:8px;background:#fff;color:#111}"
    + ".ok{display:flex;gap:8px;font-size:13px}.ok *{font-size:13px}.hp{position:absolute;left:-9999px}"
    + "button,a.b{cursor:pointer;border:0;border-radius:999px;padding:10px 16px;background:" + C.color + ";color:#fff;text-decoration:none;text-shadow:0 0 3px #0007}"
    + "button:disabled{opacity:.6}button:focus-visible,a:focus-visible,input:focus-visible,textarea:focus-visible{outline:3px solid " + C.color + ";outline-offset:2px}"
    + ".tabs{display:flex;gap:6px;margin-bottom:12px}.tabs button{background:#eee;color:#111;text-shadow:none}.tabs button[aria-pressed=true]{background:" + C.color + ";color:#fff}"
    + ".bar{position:fixed;right:14px;bottom:14px;display:flex;gap:8px;flex-wrap:wrap;justify-content:flex-end;z-index:2147483000}"
    + ".pop{position:fixed;right:14px;bottom:70px;width:min(420px,calc(100vw - 28px));max-height:calc(100vh - 90px);overflow:auto;z-index:2147483000;box-shadow:0 8px 30px #0004;border-radius:14px}"
    + "[hidden]{display:none!important}";

  function field(label, name, type, max, need) {
    var i = el(type === "textarea" ? "textarea" : "input", { name: name, maxLength: max, required: need });
    if (type !== "textarea") i.type = type; else i.rows = 3;
    return el("label", { textContent: label }, [i]);
  }

  function build(kind) {
    var check = kind === "check";
    var box = el("input", { type: "checkbox", name: "consent", required: true });
    var trap = el("input", { name: "companyUrl", type: "text", tabIndex: -1, autocomplete: "off", "aria-hidden": "true", className: "hp" });
    var out = el("p", { role: "status", "aria-live": "polite" });
    var go = el("button", { type: "submit", textContent: check ? W.checkButton : W.button });
    var form = el("form", {}, (check
      ? [field(W.site, "website", "text", 200, true), field(W.email, "contact", "email", 254, true)]
      : [field(W.name, "name", "text", 100, true), field(W.contact, "contact", "text", 254, true), field(W.message, "message", "textarea", 2000), field(W.website, "website", "text", 200)]
    ).concat([trap, el("label", { className: "ok" }, [box, el("span", { textContent: W.consent })]), go, out]));
    form.onsubmit = function (event) {
      event.preventDefault();
      var f = form.elements, body = { form: kind, consent: box.checked, v: C.v, ts: C.ts };
      ["name", "contact", "message", "website", "companyUrl"].forEach(function (n) { if (f[n]) body[n] = f[n].value; });
      go.disabled = true;
      out.textContent = check ? W.checking : "…";
      fetch(send, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(body), credentials: "omit" })
        .then(function (r) { return r.json(); })
        .then(function (a) {
          out.textContent = "";
          if (!a.ok) { out.textContent = a.message || W.failed; go.disabled = false; return; }
          var done = el("div", { role: "status", tabIndex: -1 });
          if (a.score != null) done.appendChild(el("h2", { textContent: W.score + ": " + a.score + "/100" }));
          if (a.problems) done.appendChild(el("ul", {}, a.problems.map(function (t) { return el("li", { textContent: t }); })));
          done.appendChild(el("p", { textContent: a.message }));
          form.replaceWith(done);
          done.focus();
        })
        .catch(function () { out.textContent = W.failed; go.disabled = false; });
    };
    return form;
  }

  function card() {
    var tabs = el("div", { className: "tabs" }), c = el("div", { className: "card" }, [el("h2", { textContent: W.title }), el("p", { textContent: W.intro }), tabs]);
    var kinds = [C.contact && "contact", C.check && "check"].filter(Boolean);
    // Each form sits in its own box: after sending, the form inside is replaced by the answer.
    var boxes = kinds.map(function (k) { return c.appendChild(el("div", { hidden: k !== start }, [build(k)])); });
    kinds.forEach(function (k) {
      var t = el("button", { type: "button", textContent: k === "check" ? W.tabCheck : W.tabContact, "aria-pressed": String(k === start) });
      t.onclick = function () {
        kinds.forEach(function (o, n) { boxes[n].hidden = o !== k; tabs.children[n].setAttribute("aria-pressed", String(o === k)); });
      };
      tabs.appendChild(t);
    });
    tabs.hidden = kinds.length < 2;
    return c;
  }

  function mount() {
    var host = el("div", {}), root = host.attachShadow({ mode: "open" });
    root.appendChild(el("style", { textContent: CSS }));
    if (inline) {
      root.appendChild(card());
      if (me.parentNode === document.head) document.body.appendChild(host);
      else me.parentNode.insertBefore(host, me.nextSibling);
      return;
    }
    var pop = el("div", { className: "pop", role: "dialog", "aria-label": W.title, hidden: true }, [card()]);
    var open = el("button", { type: "button", textContent: W.open, "aria-expanded": "false" });
    function show(on) {
      pop.hidden = !on;
      open.textContent = on ? W.close : W.open;
      open.setAttribute("aria-expanded", String(on));
      if (on) { var i = pop.querySelector("input"); i && i.focus(); }
    }
    open.onclick = function () { show(pop.hidden); };
    pop.onkeydown = function (e) { if (e.key === "Escape") { show(false); open.focus(); } };
    root.appendChild(pop);
    root.appendChild(el("div", { className: "bar" }, [
      C.wa && el("a", { className: "b", href: "https://wa.me/" + C.wa, target: "_blank", rel: "noopener", textContent: "WhatsApp" }),
      C.tel && el("a", { className: "b", href: "tel:" + C.tel, textContent: W.call }),
      open
    ]));
    document.body.appendChild(host);
  }

  if (document.body) mount();
  else document.addEventListener("DOMContentLoaded", mount);
})();
