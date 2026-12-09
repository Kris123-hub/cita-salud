let token = sessionStorage.getItem("cs_token") || null;
let rol = sessionStorage.getItem("cs_rol") || null;

async function api(ruta, opts = {}) {
  const headers = { "Content-Type": "application/json", ...(opts.headers || {}) };
  if (token) headers.Authorization = "Bearer " + token;
  const resp = await fetch(ruta, { ...opts, headers });
  let cuerpo = null;
  try { cuerpo = await resp.json(); } catch { /* sin cuerpo */ }
  if (!resp.ok) {
    const mensaje = cuerpo && (cuerpo.mensaje || (typeof cuerpo === "string" ? cuerpo : "")) ||
      (cuerpo && Object.values(cuerpo).map(String).join(" ")) || resp.statusText;
    throw new Error(mensaje || ("Error " + resp.status));
  }
  return cuerpo;
}

function mostrarMsg(id, texto, ok = false) {
  const el = document.getElementById(id);
  el.textContent = texto;
  el.className = "msg " + (ok ? "ok" : "err");
}

async function login() {
  const usuario = document.getElementById("login-usuario").value.trim();
  const contrasena = document.getElementById("login-contrasena").value;
  try {
    const data = await api("/api/auth/login", { method: "POST", body: JSON.stringify({ usuario, contrasena }) });
    token = data.token;
    rol = data.rol;
    sessionStorage.setItem("cs_token", token);
    sessionStorage.setItem("cs_rol", rol);
    entrar(data.nombre);
  } catch (e) {
    mostrarMsg("login-msg", e.message);
  }
}

function salir() {
  token = null;
  rol = null;
  sessionStorage.clear();
  location.reload();
}

function entrar(nombre) {
  document.getElementById("quien").textContent = nombre + " (" + rol + ")  ·  Salir";
  document.getElementById("tarjeta-login").style.display = "none";
  document.getElementById("vistas").style.display = "block";
  document.getElementById("quien").style.cursor = "pointer";
  document.getElementById("quien").onclick = salir;
  const v = document.getElementById("vistas");
  v.innerHTML = "";
  if (rol === "Admin") vAdmin(v);
  else if (rol === "Recepcionista") vRecepcion(v);
  else vPaciente(v);
}

function card(titulo, html) {
  const d = document.createElement("div");
  d.className = "card";
  d.innerHTML = "<h2>" + titulo + "</h2>" + html;
  return d;
}

function h(min) { return Math.floor(min / 60) + ":" + String(min % 60).padStart(2, "0"); }
function ffecha(dt) { return dt.split("T")[0]; }
function estadoTag(e) { return '<span class="tag ' + e.toLowerCase() + '">' + e + "</span>"; }

// ---------- Vistas ----------
function vAdmin(v) {
  v.appendChild(card("Agenda en curso", tablaAgenda()));
  v.appendChild(card("Profesionales", formProfesional()));
  v.appendChild(card("Salas", formSala()));
  v.appendChild(card("Tipos de cita", formTipo()));
  v.appendChild(card("Pacientes", formPaciente()));
  Promise.all([
    cargar("#lista-profesionales", "/api/profesionales"),
    cargar("#lista-salas", "/api/salas"),
    cargar("#lista-tipos", "/api/tipo-citas"),
    cargar("#lista-pacientes", "/api/pacientes"),
    cargar("#lista-agenda", "/api/citas"),
  ]);
}

function vRecepcion(v) {
  v.appendChild(card("Asignar cita", formAsignar()));
  v.appendChild(card("Disponibilidad", formDisponibilidad()));
  v.appendChild(card("Agenda en curso", tablaAgenda()));
  Promise.all([
    cargar("#lista-profesionales", "/api/profesionales"),
    cargar("#lista-salas", "/api/salas"),
    cargar("#lista-tipos", "/api/tipo-citas"),
    cargar("#lista-pacientes", "/api/pacientes"),
    cargar("#lista-agenda", "/api/citas"),
  ]);
}

function vPaciente(v) {
  const id = document.getElementById("login-usuario").value;
  v.appendChild(card("Mis citas", '<div id="mis-citas"></div><div class="msg" id="paciente-msg"></div>'));
  api("/api/auth/me").then(me => {
    return api("/api/citas/paciente/" + me.idPaciente || 1).then(listarPaciente).catch(e => {
      document.getElementById("mis-citas").innerHTML = "<p>" + e.message + "</p>";
    });
  });
}

function formAsignar() {
  return '<div class="fila">' +
    '<div><label>Paciente</label><select id="a-paciente"></select></div>' +
    '<div><label>Profesional</label><select id="a-profesional"></select></div>' +
    '<div><label>Sala</label><select id="a-sala"></select></div>' +
    '<div><label>Tipo de cita</label><select id="a-tipo"></select></div></div>' +
    '<div class="fila"><div><label>Fecha</label><input id="a-fecha" type="date" /></div>' +
    '<div><label>Hora (minutos desde 00:00, ej. 540 = 09:00)</label><input id="a-hora" type="number" value="540" /></div></div>' +
    '<button onclick="asignar()">Asignar cita</button><div class="msg" id="asignar-msg"></div>';
}

async function asignar() {
  try {
    const dto = {
      pacienteId: +document.getElementById("a-paciente").value,
      profesionalId: +document.getElementById("a-profesional").value,
      salaId: +document.getElementById("a-sala").value,
      tipoCitaId: +document.getElementById("a-tipo").value,
      fecha: document.getElementById("a-fecha").value,
      horaInicioMin: +document.getElementById("a-hora").value,
    };
    const cita = await api("/api/citas", { method: "POST", body: JSON.stringify(dto) });
    mostrarMsg("asignar-msg", "Cita guardada #" + cita.id + " (" + h(cita.horaInicioMin) + "–" + h(cita.horaFinMin) + ")", true);
    location.reload();
  } catch (e) {
    mostrarMsg("asignar-msg", e.message);
  }
}

function formDisponibilidad() {
  return '<div class="fila"><div><label>Fecha</label><input id="d-fecha" type="date" /></div>' +
    '<div><label>Hora (min)</label><input id="d-hora" type="number" value="540" /></div>' +
    '<div><label>Duración (min)</label><input id="d-duracion" type="number" value="30" /></div></div>' +
    '<button onclick="disponibilidad()">Consultar libres</button><div id="dispo-resultado"></div>';
}

async function disponibilidad() {
  const f = document.getElementById("d-fecha").value;
  const hora = document.getElementById("d-hora").value;
  const dur = document.getElementById("d-duracion").value;
  const r = await api(`/api/citas/disponibilidad?fecha=${f}&hora=${hora}&duracion=${dur}`);
  document.getElementById("dispo-resultado").innerHTML =
    "<p><b>Profesionales libres:</b> " + r.profesionales.map(x => x.nombre).join(", ") + "</p>" +
    "<p><b>Salas libres:</b> " + r.salas.map(x => x.nombre).join(", ") + "</p>";
}

function formProfesional() {
  return '<div class="fila"><div><label>Nombre</label><input id="p-nombre" /></div>' +
    '<div><label>Especialidad</label><input id="p-especialidad" /></div>' +
    '<div><label>Teléfono</label><input id="p-telefono" /></div></div>' +
    '<button onclick="agregarProfesional()">Registrar profesional</button>' +
    '<div class="msg" id="prof-msg"></div><table><thead><tr><th>Nombre</th><th>Especialidad</th><th>Teléfono</th></tr></thead>' +
    '<tbody id="lista-profesionales"></tbody></table>';
}

async function agregarProfesional() {
  try {
    await api("/api/profesionales", { method: "POST", body: JSON.stringify({
      nombre: document.getElementById("p-nombre").value,
      especialidad: document.getElementById("p-especialidad").value,
      telefono: document.getElementById("p-telefono").value,
    }) });
    mostrarMsg("prof-msg", "Profesional registrado.", true);
    location.reload();
  } catch (e) {
    mostrarMsg("prof-msg", e.message);
  }
}

function formSala() {
  return '<div class="fila"><div><label>Número</label><input id="s-numero" type="number" /></div>' +
    '<div><label>Capacidad</label><input id="s-capacidad" type="number" value="1" /></div></div>' +
    '<button onclick="agregarSala()">Registrar sala</button><div class="msg" id="sala-msg"></div>' +
    '<table><thead><tr><th>Sala</th><th>Capacidad</th><th>En servicio</th></tr></thead><tbody id="lista-salas"></tbody></table>';
}

async function agregarSala() {
  try {
    await api("/api/salas", { method: "POST", body: JSON.stringify({
      numero: +document.getElementById("s-numero").value,
      capacidad: +document.getElementById("s-capacidad").value,
    }) });
    mostrarMsg("sala-msg", "Sala registrada.", true);
    location.reload();
  } catch (e) {
    mostrarMsg("sala-msg", e.message);
  }
}

function formTipo() {
  return '<div class="fila"><div><label>Nombre</label><input id="t-nombre" /></div>' +
    '<div><label>Duración (min)</label><input id="t-duracion" type="number" value="30" /></div></div>' +
    '<button onclick="agregarTipo()">Crear tipo de cita</button><div class="msg" id="tipo-msg"></div>' +
    '<table><thead><tr><th>Tipo</th><th>Duración</th></tr></thead><tbody id="lista-tipos"></tbody></table>';
}

async function agregarTipo() {
  try {
    await api("/api/tipo-citas", { method: "POST", body: JSON.stringify({
      nombre: document.getElementById("t-nombre").value,
      duracionMinutos: +document.getElementById("t-duracion").value,
    }) });
    mostrarMsg("tipo-msg", "Tipo creado.", true);
    location.reload();
  } catch (e) {
    mostrarMsg("tipo-msg", e.message);
  }
}

function formPaciente() {
  return '<div class="fila"><div><label>Nombre</label><input id="pc-nombre" /></div>' +
    '<div><label>Teléfono</label><input id="pc-telefono" /></div></div>' +
    '<button onclick="agregarPaciente()">Registrar paciente</button><div class="msg" id="pac-msg"></div>' +
    '<table><thead><tr><th>Nombre</th><th>Teléfono</th></tr></thead><tbody id="lista-pacientes"></tbody></table>';
}

async function agregarPaciente() {
  try {
    await api("/api/pacientes", { method: "POST", body: JSON.stringify({
      nombre: document.getElementById("pc-nombre").value,
      telefono: document.getElementById("pc-telefono").value,
    }) });
    mostrarMsg("pac-msg", "Paciente registrado.", true);
    location.reload();
  } catch (e) {
    mostrarMsg("pac-msg", e.message);
  }
}

function tablaAgenda() {
  return '<table><thead><tr><th>Fecha</th><th>Hora</th><th>Paciente</th><th>Profesional</th><th>Sala</th><th>Tipo</th><th>Estado</th></tr></thead>' +
    '<tbody id="lista-agenda"></tbody></table>';
}

async function cargar(selector, ruta) {
  const data = await api(ruta);
  const tbody = document.querySelector(selector);
  if (!tbody) return;
  if (ruta === "/api/profesionales") {
    tbody.innerHTML = data.map(p => "<tr><td>" + p.nombre + "</td><td>" + p.especialidad + "</td><td>" + p.telefono + "</td></tr>").join("");
    rellenar("a-profesional", data.map(p => [p.id, p.nombre]));
  } else if (ruta === "/api/salas") {
    tbody.innerHTML = data.map(s => "<tr><td>Sala " + s.numero + "</td><td>" + s.capacidad + "</td><td>" + (s.enServicio ? "Sí" : "No") + "</td></tr>").join("");
    rellenar("a-sala", data.map(s => [s.id, "Sala " + s.numero]));
  } else if (ruta === "/api/tipo-citas") {
    tbody.innerHTML = data.map(t => "<tr><td>" + t.nombre + "</td><td>" + t.duracionMinutos + "</td></tr>").join("");
    rellenar("a-tipo", data.map(t => [t.id, t.nombre]));
  } else if (ruta === "/api/pacientes") {
    tbody.innerHTML = data.map(p => "<tr><td>" + p.nombre + "</td><td>" + p.telefono + "</td></tr>").join("");
    rellenar("a-paciente", data.map(p => [p.id, p.nombre]));
  } else if (ruta === "/api/citas") {
    tbody.innerHTML = data.map(c =>
      "<tr><td>" + ffecha(c.fecha) + "</td><td>" + h(c.horaInicioMin) + "–" + h(c.horaFinMin) + "</td><td>" +
      c.pacienteNombre + "</td><td>" + c.profesionalNombre + "</td><td>Sala " + c.salaNumero + "</td><td>" +
      c.tipoCitaNombre + "</td><td>" + estadoTag(c.estado) + "</td></tr>").join("");
  }
}

function rellenar(id, items) {
  const sel = document.getElementById(id);
  if (sel) sel.innerHTML = items.map(([v, t]) => '<option value="' + v + '">' + t + "</option>").join("");
}

async function listarPaciente(citas) {
  const d = document.getElementById("mis-citas");
  if (!d) return;
  d.innerHTML = citas.length
    ? "<table><thead><tr><th>Fecha</th><th>Hora</th><th>Profesional</th><th>Sala</th><th>Estado</th></tr></thead><tbody>" +
      citas.map(c => "<tr><td>" + ffecha(c.fecha) + "</td><td>" + h(c.horaInicioMin) + "–" + h(c.horaFinMin) + "</td><td>" +
      c.profesionalNombre + "</td><td>Sala " + c.salaNumero + "</td><td>" + estadoTag(c.estado) + "</td></tr>").join("") + "</tbody></table>"
    : "<p>Aún no tiene citas asignadas.</p>";
}

if (token && rol) {
  api("/api/auth/me").then(me => entrar(me.nombreCompleto)).catch(salir);
}
