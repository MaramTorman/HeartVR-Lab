let token;
const $ = (s) => document.querySelector(s);
const say = (t) => {
  $('#msg').textContent = t;
};
const form = $('#part');

async function api(method, url, body) {
  const res = await fetch(url, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) },
    body: body && JSON.stringify(body),
  });
  const data = res.status === 204 ? null : await res.json();
  if (!res.ok) throw new Error(data.error.message);
  return data;
}
const run = (fn) => async (e) => {
  e.preventDefault();
  say('Loading...');
  try {
    await fn(e);
  } catch (err) {
    say(err.message);
  }
};

async function load() {
  const parts = await api('GET', '/api/heart-parts');
  $('#list').replaceChildren(
    ...parts.map((p) => {
      const li = document.createElement('li');
      li.textContent = `${p.name} (${p.partType})`;
      const edit = document.createElement('button');
      edit.textContent = 'Edit';
      edit.onclick = () =>
        ['id', 'name', 'partType', 'description', 'function', 'modelReference'].forEach((k) => {
          form.elements[k].value = p[k] || '';
        });
      const del = document.createElement('button');
      del.textContent = 'Delete';
      del.onclick = run(async () => {
        if (!confirm(`Delete ${p.name}?`)) return say('');
        await api('DELETE', `/api/heart-parts/${p.id}`);
        await load();
        say('Deleted successfully.');
      });
      li.append(edit, del);
      return li;
    }),
  );
}

$('#login').onsubmit = run(async (e) => {
  const data = await api('POST', '/api/auth/login', Object.fromEntries(new FormData(e.target)));
  if (data.user.role !== 'ADMIN') throw new Error('Admin role required');
  token = data.accessToken;
  e.target.hidden = true;
  $('#panel').hidden = false;
  await load();
  say('');
});

form.onsubmit = run(async () => {
  const { id, ...body } = Object.fromEntries(new FormData(form));
  await api(id ? 'PUT' : 'POST', `/api/heart-parts${id ? `/${id}` : ''}`, body);
  form.reset();
  form.elements.id.value = '';
  await load();
  say('Saved successfully.');
});
form.onreset = () => {
  form.elements.id.value = '';
};
