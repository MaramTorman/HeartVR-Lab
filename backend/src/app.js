const express = require('express');
const path = require('path');
const { authService, heartPartService } = require('./services');
const { authenticate, requireAdmin, errorHandler } = require('./middleware');

module.exports = ({ users, parts }) => {
  const app = express();
  const auth = authService(users);
  const heart = heartPartService(parts);
  app.use(express.json());
  app.use('/admin', express.static(path.join(__dirname, '../public/admin')));
  app.get('/', (req, res) => res.send('Welcome to HeartVR Lab!'));

  app.post('/api/auth/register', async (req, res) => res.status(201).json(await auth.register(req.body)));
  app.post('/api/auth/login', async (req, res) => res.json(await auth.login(req.body)));
  app.get('/api/auth/me', authenticate, (req, res) => res.json({ id: req.user.id, role: req.user.role }));

  const r = express.Router();
  r.use(authenticate);
  r.get('/', async (req, res) => res.json(await heart.list()));
  r.get('/:id', async (req, res) => res.json(await heart.get(req.params.id)));
  r.post('/', requireAdmin, async (req, res) => res.status(201).json(await heart.create(req.body)));
  r.put('/:id', requireAdmin, async (req, res) => res.json(await heart.update(req.params.id, req.body)));
  r.delete('/:id', requireAdmin, async (req, res) => {
    await heart.remove(req.params.id);
    res.status(204).end();
  });
  app.use('/api/heart-parts', r);

  app.use(errorHandler);
  return app;
};
