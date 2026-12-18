const $ = id => document.getElementById(id);
function notice(message, kind="info") {
  $("notice").className = `alert alert-${kind}`; $("notice").textContent = message;
}
async function api(url, options={}) {
  const response = await fetch(url, {credentials:"same-origin", headers:{"Content-Type":"application/json"}, ...options});
  if (!response.ok) {
    let message = `Ошибка ${response.status}`;
    try { const body = await response.json(); message = body.error || body.detail || message; } catch {}
    throw new Error(message);
  }
  return response.status === 204 ? null : response.json();
}
async function loadClasses() {
  try {
    const term = encodeURIComponent($("search").value);
    const items = await api(`/api/classes?search=${term}`);
    $("classes").innerHTML = "";
    items.forEach(item => {
      const row = document.createElement("div"); row.className = "list-group-item";
      row.textContent = `#${item.classId} · ${item.className} · ${new Date(item.startsAt).toLocaleString()} · ${item.room || "Зал не указан"} · мест: ${item.capacity}`;
      $("classes").append(row);
    });
  } catch(e) { notice(e.message, "danger"); }
}
$("loginBtn").onclick = async () => {
  try {
    const user = await api("/api/auth/login", {method:"POST", body:JSON.stringify({username:$("username").value,password:$("password").value})});
    $("login").classList.add("hidden"); $("dashboard").classList.remove("hidden"); $("logout").classList.remove("hidden");
    $("who").textContent = `${user.username} (${user.role})`; notice("Вход выполнен.", "success"); loadClasses();
  } catch(e) { notice("Не удалось войти. Проверьте логин и пароль.", "danger"); }
};
$("logout").onclick = async () => { try { await api("/api/auth/logout",{method:"POST"}); location.reload(); } catch(e){notice(e.message,"danger");} };
$("searchBtn").onclick = loadClasses;
$("bookBtn").onclick = async () => {
  try {
    await api("/api/bookings",{method:"POST",body:JSON.stringify({clientId:Number($("clientId").value),classId:Number($("classId").value)})});
    notice("Запись создана.", "success");
  } catch(e) { notice(e.message, "danger"); }
};
$("clientsBtn").onclick = async () => {
  try { $("output").textContent = JSON.stringify(await api("/api/clients"),null,2); }
  catch(e){notice(e.message,"danger");}
};
$("paymentsBtn").onclick = async () => {
  try { $("output").textContent = JSON.stringify(await api("/api/payments"),null,2); }
  catch(e){notice(e.message,"danger");}
};

$("updateClassBtn").onclick = async () => {
  try {
    const id = Number($("editId").value);
    const startsAt = new Date($("editStart").value).toISOString();
    await api(`/api/classes/${id}`, {method:"PUT", body:JSON.stringify({
      trainerId:Number($("editTrainer").value), className:$("editName").value,
      startsAt, durationMinutes:Number($("editDuration").value),
      room:$("editRoom").value, capacity:Number($("editCapacity").value)
    })});
    notice("Расписание обновлено.", "success"); loadClasses();
  } catch(e) { notice(e.message, "danger"); }
};

// Общая функция выводит полученные данные в текстовом виде.
async function showData(url) {
  try { $("output").textContent = JSON.stringify(await api(url), null, 2); }
  catch(e) { notice(e.message, "danger"); }
}
$("trainersBtn").onclick = () => showData("/api/trainers");
$("subscriptionsBtn").onclick = () => showData("/api/subscriptions");
$("visitsBtn").onclick = () => showData("/api/visits");
$("clientsBtn").onclick = () => showData("/api/clients");
$("paymentsBtn").onclick = () => showData("/api/payments");
$("addClientBtn").onclick = async () => {
  try {
    await api("/api/clients", {method:"POST", body:JSON.stringify({
      lastName:$("newLastName").value, firstName:$("newFirstName").value,
      middleName:null, phone:$("newPhone").value, email:$("newEmail").value || null, birthDate:null
    })});
    notice("Клиент добавлен.", "success");
    ["newLastName", "newFirstName", "newPhone", "newEmail"].forEach(id => $(id).value = "");
  } catch(e) { notice(e.message, "danger"); }
};
