import { after, before, beforeEach, test } from 'node:test';
import { readFileSync } from 'node:fs';
import {
  assertFails, assertSucceeds, initializeTestEnvironment
} from '@firebase/rules-unit-testing';
import {
  collection, deleteDoc, doc, getDoc, getDocs, serverTimestamp, setDoc, setLogLevel, Timestamp, updateDoc
} from 'firebase/firestore';

const HOUR = 3600 * 1000;
let environment, ana, bia, visitor;

const dayOf = date => date.toISOString().slice(0, 10).replaceAll('-', '');
const today = () => dayOf(new Date());
const daysAgo = days => dayOf(new Date(Date.now() - days * 24 * HOUR));

const game = changes => ({
  player: 'ana', nickname: 'Ana', country: 'BR', receivedAt: serverTimestamp(), game: '{"version":1}', ...changes
});
const send = (database, id, data = game()) => setDoc(doc(database, 'queue', id), data);

before(async () => {
  setLogLevel('silent');
  environment = await initializeTestEnvironment({
    projectId: 'demo-scrambled-net',
    firestore: { rules: readFileSync('firestore.rules', 'utf8') }
  });
  ana = environment.authenticatedContext('ana').firestore();
  bia = environment.authenticatedContext('bia').firestore();
  visitor = environment.unauthenticatedContext().firestore();
});

beforeEach(async () => {
  await environment.clearFirestore();
  await environment.withSecurityRulesDisabled(async context => {
    const database = context.firestore();
    await setDoc(doc(database, 'seeds', today()), { seed: 5 });
    await setDoc(doc(database, 'leaderboards', `${today()}-0`), { day: 1 });
    await setDoc(doc(database, 'results', 'r'), { clicks: 1 });
    await setDoc(doc(database, 'refused', 'r'), { reason: 'x' });
    await setDoc(doc(database, 'reviews', 'ana'), { hide: true });
  });
});

after(() => environment.cleanup());

test('a player reads the seed and the leaderboards', async () => {
  await assertSucceeds(getDoc(doc(ana, 'seeds', today())));
  await assertSucceeds(getDoc(doc(ana, 'leaderboards', `${today()}-0`)));
});

test('who did not sign in reads and sends nothing', async () => {
  await assertSucceeds(getDoc(doc(visitor, 'seeds', today())));
  await assertFails(setDoc(doc(visitor, 'seeds', today()), { seed: 6 }));
  await assertFails(getDoc(doc(visitor, 'leaderboards', `${today()}-0`)));
  await assertFails(send(visitor, `ana-${today()}-0`));
});

test('nobody lists a collection', async () => {
  for (const name of ['seeds', 'leaderboards', 'queue', 'results', 'refused', 'reports', 'reviews', 'removals', 'other'])
    await assertFails(getDocs(collection(ana, name)));
});

test('nobody writes what belongs to the server', async () => {
  for (const [name, id] of [['seeds', today()], ['leaderboards', `${today()}-0`], ['results', 'r'], ['refused', 'r'],
    ['reviews', 'ana']]) {
    await assertFails(setDoc(doc(ana, name, id), { seed: 1 }));
    await assertFails(setDoc(doc(ana, name, 'new'), { seed: 1 }));
    await assertFails(deleteDoc(doc(ana, name, id)));
  }
  await assertFails(getDoc(doc(ana, 'results', 'r')));
  await assertFails(getDoc(doc(ana, 'refused', 'r')));
  await assertFails(getDoc(doc(ana, 'reviews', 'ana')));
});

test('a player sends one game of each level', async () => {
  for (let level = 0; level < 5; level++)
    await assertSucceeds(send(ana, `ana-${today()}-${level}`));
  const noName = game();
  delete noName.nickname;
  delete noName.country;
  await assertSucceeds(send(bia, `bia-${today()}-0`, { ...noName, player: 'bia' }));
});

test('a game that was sent is out of reach', async () => {
  const id = `ana-${today()}-0`;
  await assertSucceeds(send(ana, id));
  await assertFails(send(ana, id));
  await assertFails(updateDoc(doc(ana, 'queue', id), { game: 'other' }));
  await assertFails(deleteDoc(doc(ana, 'queue', id)));
  await assertFails(getDoc(doc(ana, 'queue', id)));
  await assertFails(getDoc(doc(bia, 'queue', id)));
});

test('nobody sends in the name of another', async () => {
  await assertFails(send(bia, `ana-${today()}-0`));
  await assertFails(send(bia, `bia-${today()}-0`));
  await assertFails(send(bia, `ana-${today()}-0`, game({ player: 'bia' })));
});

test('only this day and these levels', async () => {
  for (const id of [`ana-${today()}-5`, `ana-${today()}-00`, `ana-${today()}`, `ana-${daysAgo(-1)}-0`,
    `ana-${daysAgo(2)}-0`, `x-ana-${today()}-0`, 'ana', 'anything'])
    await assertFails(send(ana, id));
});

test('yesterday only counts in the first hour', async () => {
  const isFirstHour = new Date().getUTCHours() === 0;
  await (isFirstHour ? assertSucceeds : assertFails)(send(ana, `ana-${daysAgo(1)}-0`));
});

test('strange games are refused', async () => {
  const id = `ana-${today()}-0`;
  for (const changes of [
    { extra: 1 }, { failures: -5 }, { game: '' }, { game: 5 }, { game: null }, { game: 'x'.repeat(262145) },
    { nickname: 'x'.repeat(33) }, { nickname: 7 }, { country: 'Brasil' }, { country: 'br' }, { country: 5 }, { receivedAt: Timestamp.fromMillis(Date.now() - HOUR) },
    { receivedAt: 'now' }
  ])
    await assertFails(send(ana, id, game(changes)));
  await assertFails(send(ana, id, { player: 'ana', receivedAt: serverTimestamp() }));
  await assertSucceeds(send(ana, id, game({ game: 'x'.repeat(262144) })));
});

const report = changes => ({ player: 'bia', board: `${today()}-0`, receivedAt: serverTimestamp(), ...changes });

test('a player reports another one once', async () => {
  const mine = doc(ana, 'reports', 'ana-bia');
  await assertSucceeds(setDoc(mine, report()));
  await assertFails(setDoc(mine, report()));
  await assertFails(deleteDoc(mine));
  await assertFails(getDoc(mine));
});

test('strange reports are refused', async () => {
  await assertFails(setDoc(doc(visitor, 'reports', 'ana-bia'), report()));
  await assertFails(setDoc(doc(ana, 'reports', 'caio-bia'), report()));
  await assertFails(setDoc(doc(ana, 'reports', 'ana-caio'), report()));
  await assertFails(setDoc(doc(ana, 'reports', 'ana-ana'), report({ player: 'ana' })));
  await assertFails(setDoc(doc(ana, 'reports', 'ana-b.a'), report({ player: 'b.a' })));
  for (const changes of [{ extra: 1 }, { board: 'x' }, { board: `${today()}-5` }, { board: 5 }, { player: 5 },
    { receivedAt: Timestamp.fromMillis(Date.now() - HOUR) }])
    await assertFails(setDoc(doc(ana, 'reports', 'ana-bia'), report(changes)));
});

test('a player asks to be erased, and nobody asks for another', async () => {
  const mine = doc(ana, 'removals', 'ana');
  const request = { receivedAt: serverTimestamp() };
  await assertFails(setDoc(doc(bia, 'removals', 'ana'), request));
  await assertFails(setDoc(doc(visitor, 'removals', 'ana'), request));
  await assertFails(setDoc(mine, { ...request, extra: 1 }));
  await assertFails(setDoc(mine, { receivedAt: 'now' }));
  await assertSucceeds(setDoc(mine, request));
  await assertSucceeds(setDoc(mine, request));
  await assertFails(deleteDoc(mine));
  await assertFails(getDoc(mine));
});
