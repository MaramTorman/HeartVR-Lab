process.env.JWT_SECRET = 'test-secret';
const request = require('supertest');
const jwt = require('jsonwebtoken');
const createApp = require('../src/app');

// Mocked repositories: no database needed
const store = [];
const users = {
  findByEmail: async (email) => store.find((u) => u.email === email),
  create: async (d) => {
    const u = { id: '1', ...d };
    store.push(u);
    return u;
  },
};
const parts = { findAll: async () => [], findById: async () => null, create: async (d) => ({ id: '9', ...d }) };
const app = createApp({ users, parts });
const bearer = (role) => `Bearer ${jwt.sign({ id: '1', role }, 'test-secret')}`;
const account = { username: 'Test', email: 'a@b.com', password: 'password123' };
const part = { name: 'X', partType: 'valve', description: 'd', function: 'f' };

test('register hashes the password and ignores role', async () => {
  const res = await request(app)
    .post('/api/auth/register')
    .send({ ...account, role: 'ADMIN' });
  expect(res.status).toBe(201);
  expect(res.body.role).toBe('STUDENT');
  expect(store[0].passwordHash).not.toBe(account.password);
});
test('used email gives 409', async () => {
  expect((await request(app).post('/api/auth/register').send(account)).status).toBe(409);
});
test('invalid registration gives 400', async () => {
  expect((await request(app).post('/api/auth/register').send({ email: 'bad' })).status).toBe(400);
});
test('login: right password 200, wrong 401', async () => {
  expect((await request(app).post('/api/auth/login').send(account)).body.accessToken).toBeDefined();
  expect(
    (
      await request(app)
        .post('/api/auth/login')
        .send({ ...account, password: 'wrong-pass' })
    ).status,
  ).toBe(401);
});
test('protected routes check token and role', async () => {
  expect((await request(app).get('/api/heart-parts')).status).toBe(401);
  expect((await request(app).post('/api/heart-parts').set('Authorization', bearer('STUDENT')).send(part)).status).toBe(
    403,
  );
  expect((await request(app).post('/api/heart-parts').set('Authorization', bearer('ADMIN')).send(part)).status).toBe(
    201,
  );
});
test('missing id 404, bad type 400, bad JSON 400', async () => {
  expect((await request(app).get('/api/heart-parts/none').set('Authorization', bearer('STUDENT'))).status).toBe(404);
  expect(
    (
      await request(app)
        .post('/api/heart-parts')
        .set('Authorization', bearer('ADMIN'))
        .send({ ...part, partType: 'x' })
    ).status,
  ).toBe(400);
  expect((await request(app).post('/api/auth/login').set('Content-Type', 'application/json').send('{bad')).status).toBe(
    400,
  );
});
