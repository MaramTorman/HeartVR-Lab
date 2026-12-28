// Runs only when TEST_DATABASE_URL points to an empty, throwaway database
const url = process.env.TEST_DATABASE_URL;
(url ? describe : describe.skip)('with a real database', () => {
  process.env.JWT_SECRET = 'test-secret';
  const request = require('supertest');
  const { PrismaClient } = require('@prisma/client');
  const createApp = require('../src/app');
  const { userRepository, heartPartRepository } = require('../src/repositories');
  let db, app;

  beforeAll(() => {
    db = new PrismaClient({ datasources: { db: { url } } });
    app = createApp({ users: userRepository(db), parts: heartPartRepository(db) });
  });
  afterAll(() => db.$disconnect());

  test('register, log in, then add, edit and delete a part', async () => {
    const account = { username: 'It', email: `it${Date.now()}@test.com`, password: 'password123' };
    await request(app).post('/api/auth/register').send(account).expect(201);
    await db.user.update({ where: { email: account.email }, data: { role: 'ADMIN' } });
    const login = await request(app).post('/api/auth/login').send(account).expect(200);
    const auth = { Authorization: `Bearer ${login.body.accessToken}` };
    const part = { name: 'Test part', partType: 'valve', description: 'd', function: 'f' };

    const { body } = await request(app).post('/api/heart-parts').set(auth).send(part).expect(201);
    const path = `/api/heart-parts/${body.id}`;
    await request(app)
      .put(path)
      .set(auth)
      .send({ ...part, name: 'Edited' })
      .expect(200);
    expect((await request(app).get(path).set(auth)).body.name).toBe('Edited');
    await request(app).delete(path).set(auth).expect(204);
    await request(app).get(path).set(auth).expect(404);
    await db.user.delete({ where: { email: account.email } });
  });
});
