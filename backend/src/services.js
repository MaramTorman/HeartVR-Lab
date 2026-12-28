// Business rules. Repositories are passed in, so tests can mock them.
const bcrypt = require('bcryptjs');
const jwt = require('jsonwebtoken');
const AppError = require('./errors');

const bad = (msg) => new AppError(400, 'INVALID_INPUT', msg);
const text = (v, max) => typeof v === 'string' && v.trim().length > 0 && v.trim().length <= max;
const TYPES = ['chamber', 'valve', 'vessel'];

exports.authService = (users) => ({
  async register({ username, email, password } = {}) {
    if (!text(username, 50)) throw bad('Username is required');
    if (!text(email, 255) || !/^\S+@\S+\.\S+$/.test(email.trim())) throw bad('Valid email is required');
    if (typeof password !== 'string' || password.length < 8 || password.length > 72)
      throw bad('Password must be 8-72 characters');
    const mail = email.trim().toLowerCase();
    const taken = new AppError(409, 'EMAIL_USED', 'This email is already registered');
    if (await users.findByEmail(mail)) throw taken;
    // role is fixed here (BR-07): the caller cannot choose ADMIN
    const u = await users
      .create({
        username: username.trim(),
        email: mail,
        passwordHash: await bcrypt.hash(password, 10),
        role: 'STUDENT',
      })
      .catch((e) => {
        throw e.code === 'P2002' ? taken : e;
      });
    return { id: u.id, username: u.username, email: u.email, role: u.role };
  },
  async login({ email, password } = {}) {
    if (!text(email, 255) || !text(password, 72)) throw bad('Email and password are required');
    const u = await users.findByEmail(email.trim().toLowerCase());
    if (!u || !(await bcrypt.compare(password, u.passwordHash)))
      throw new AppError(401, 'BAD_CREDENTIALS', 'Wrong email or password');
    const accessToken = jwt.sign({ id: u.id, role: u.role }, process.env.JWT_SECRET, { expiresIn: '2h' });
    return { accessToken, user: { id: u.id, role: u.role } };
  },
});

function clean(body = {}) {
  const { name, partType, description, function: fn, displayOrder, modelReference } = body;
  if (!text(name, 120)) throw bad('Name is required');
  if (!TYPES.includes(partType)) throw bad(`partType must be one of: ${TYPES.join(', ')}`);
  if (!text(description, 2000) || !text(fn, 2000)) throw bad('Description and function are required');
  if (displayOrder != null && !Number.isInteger(displayOrder)) throw bad('displayOrder must be an integer');
  if (modelReference != null && (typeof modelReference !== 'string' || modelReference.length > 255))
    throw bad('Invalid modelReference');
  return { name: name.trim(), partType, description, function: fn, displayOrder, modelReference };
}

exports.heartPartService = (parts) => {
  const get = async (id) => {
    const part = await parts.findById(id);
    if (!part) throw new AppError(404, 'NOT_FOUND', 'Heart part not found');
    return part;
  };
  return {
    list: () => parts.findAll(),
    get,
    create: async (body) => parts.create(clean(body)),
    update: async (id, body) => {
      const data = clean(body);
      await get(id);
      return parts.update(id, data);
    },
    remove: async (id) => {
      await get(id);
      await parts.remove(id);
    },
  };
};
