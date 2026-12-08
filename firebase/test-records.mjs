// Run against disposable Firebase Auth and Realtime Database emulators.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { randomUUID } from 'node:crypto';

// The same atomic fields as WalletEntry.Changes in the game. Only a local demo emulator is accepted above.
test('wallet settles the score and ad once, buys four cursor styles and restores purchases', async () => {
    const user = await guest(), other = await guest();
    const uid = user.localId, token = user.idToken;
    const read = async (path, who = token) => {
        const target = new URL('/' + path + '.json', database);
        target.searchParams.set('ns', project + '-default-rtdb'); target.searchParams.set('auth', who);
        return fetch(target);
    };
    const patch = async (id, kind, item, delta, who = token) => {
        const changes = {
            ['wallets/' + uid + '/coins']: { '.sv': { increment: delta } },
            ['wallets/' + uid + '/last']: id,
            ['walletEvents/' + uid + '/' + id]: { kind, item, delta }
        };
        if (kind === 'purchase') {
            changes['purchases/' + uid + '/' + id] = { product: item, time: { '.sv': 'timestamp' } };
            if (item === 'no_ads') changes['wallets/' + uid + '/noAds'] = true;
        }
        if (kind === 'unlock') changes['wallets/' + uid + '/cursors/' + item] = true;
        const target = new URL('/.json', database);
        target.searchParams.set('ns', project + '-default-rtdb'); target.searchParams.set('auth', who);
        return fetch(target, { method: 'PATCH', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(changes) });
    };
    const key = () => randomUUID().replaceAll('-', '');
    const balance = async () => (await read('wallets/' + uid + '/coins')).json();
    const run = key();
    assert.equal((await record(uid, token, 'PUT', {name:'Cursor',score:150})).status, 200);
    assert.equal((await patch('r' + run,'round',run,150)).status, 200);
    assert.equal(await balance(), 150);
    assert.equal((await patch('r' + run,'round',run,150)).status, 401);
    assert.equal((await patch('a' + run,'bonus',run,150)).status, 200);
    assert.equal((await patch('a' + run,'bonus',run,150)).status, 401);
    assert.equal(await balance(), 300);
    assert.equal((await (await read('scores/' + uid)).json()).score, 150);
    assert.equal((await patch('u' + key(),'unlock','stream',-600)).status, 401);
    const fork = key();
    assert.equal((await patch('r' + fork,'round',fork,125,other.idToken)).status, 401);
    const purchases = ['p' + key(), 'p' + key(), 'p' + key()];
    const pack = await Promise.all(purchases.map(id => patch(id,'purchase','cursor_1200',1200)));
    assert.deepEqual(pack.map(r => r.status), [200,200,200]);
    assert.equal(await balance(), 3900);
    assert.equal((await patch(purchases[0],'purchase','cursor_1200',1200)).status, 401);
    for (const [cursor, price] of [['stream',600],['pivot',1200],['crest',1800]]) {
        const both = await Promise.all([0,1].map(() => patch('u' + key(),'unlock',cursor,-price)));
        assert.deepEqual(both.map(r => r.status).sort(), [200,401]);
    }
    const permanent = 'p' + key();
    assert.equal((await patch(permanent,'purchase','no_ads',0)).status, 200);
    assert.equal((await patch('p' + key(),'purchase','no_ads',0)).status, 401);
    assert.equal(await balance(), 300);
    const restored = await (await read('wallets/' + uid)).json();
    assert.deepEqual(restored.cursors, {stream:true,pivot:true,crest:true});
    assert.equal(restored.noAds, true);
    const receipts = await (await read('purchases/' + uid)).json();
    assert.equal(Object.keys(receipts).length, 4);
    assert.equal(receipts[permanent].product, 'no_ads');
    assert.equal(typeof receipts[permanent].time, 'number');
    assert.equal((await read('wallets/' + uid, other.idToken)).status, 401);
});

function emulator(variable) {
    const value = process.env[variable];
    if (!/^127\.0\.0\.1:\d+$/.test(value ?? '')) throw new Error('Set ' + variable + ' to a loopback emulator');
    return 'http://' + value;
}

const auth = emulator('FIREBASE_AUTH_EMULATOR_HOST');
const database = emulator('FIREBASE_DATABASE_EMULATOR_HOST');
const project = 'demo-cursordash';

async function guest() {
    const result = await fetch(auth + '/identitytoolkit.googleapis.com/v1/accounts:signUp?key=local-test', {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ returnSecureToken: true })
    });
    assert.equal(result.status, 200, 'Anonymous Authentication is available');
    return result.json();
}

function record(uid, token, method = 'GET', value, collection = 'scores') {
    const url = new URL('/' + collection + '/' + uid + '.json', database);
    url.searchParams.set('ns', project + '-default-rtdb');
    if (token) url.searchParams.set('auth', token);
    return fetch(url, { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(value) });
}

test('ad receipts merge both devices, survive replay and protect account totals', async t => {
    const user = await guest(), other = await guest();
    const ads = (method, body, token = user.idToken, subpath = '') =>
        record(user.localId + subpath, token, method, body, 'adstats');
    const newId = () => randomUUID().replaceAll('-', '');
    const event = (kind, id) => ({ [kind]: { '.sv': { increment: 1 } }, ['events/' + id]: kind, lastEvent: id });
    const first = newId(), second = newId(), earned = newId();
    const session = await fetch(auth + '/securetoken.googleapis.com/v1/token?key=local-test', {
        method: 'POST', body: new URLSearchParams({ grant_type: 'refresh_token', refresh_token: user.refreshToken })
    });
    const secondSession = await session.json();
    assert.equal(secondSession.user_id, user.localId);
    const concurrent = await Promise.all([
        ads('PATCH', event('interstitial', first)),
        ads('PATCH', event('interstitial', second), secondSession.id_token)
    ]);
    assert.deepEqual(concurrent.map(r => r.status), [200, 200]);
    assert.equal((await ads('PATCH', event('rewarded', earned))).status, 200);
    const before = await (await ads('GET')).json();
    assert.deepEqual(before, {
        interstitial: 2, rewarded: 1, lastEvent: earned,
        events: { [first]: 'interstitial', [second]: 'interstitial', [earned]: 'rewarded' }
    });
    const fake = newId();
    const denied = [
        ['duplicate after lost callback', () => ads('PATCH', event('interstitial', first))],
        ['same receipt used for another format', () => ads('PATCH', event('interstitial', earned))],
        ['increment without a receipt', () => ads('PATCH', { rewarded: { '.sv': { increment: 1 } } })],
        ['receipt without an increment', () => ads('PATCH', { ['events/' + fake]: 'rewarded', lastEvent: fake })],
        ['increase by two', () => ads('PATCH', { ...event('rewarded', fake), rewarded: 3 })],
        ['foreign read', () => ads('GET', undefined, other.idToken)],
        ['foreign write', () => ads('PATCH', event('rewarded', fake), other.idToken)],
        ['signed-out write', () => ads('PATCH', event('rewarded', fake), null)],
        ['delete original receipt', () => ads('DELETE', undefined, user.idToken, '/events/' + first)],
        ['delete counter', () => ads('DELETE', undefined, user.idToken, '/rewarded')],
        ['unsupported format', () => ads('PATCH', event('banner', fake))]
    ];
    for (const [label, run] of denied)
        await t.test(label, async () => assert.ok([401, 403].includes((await run()).status)));
    assert.equal(await (await ads('GET', undefined, user.idToken, '/events/' + first)).json(), 'interstitial');
    assert.deepEqual(await (await ads('GET')).json(), before);
});

test('the same refresh credential signs in to the original anonymous player', async () => {
    const player = await guest();
    const response = await fetch(auth + '/securetoken.googleapis.com/v1/token?key=local-test', {
        method: 'POST', body: new URLSearchParams({ grant_type: 'refresh_token', refresh_token: player.refreshToken })
    });
    assert.equal(response.status, 200);
    assert.equal((await response.json()).user_id, player.localId);
});

test('a rewarded final improves the same personal record and indexed public ranking', async () => {
    const user = await guest();
    const save = score => record(user.localId, user.idToken, 'PUT', { name: 'Reward test', score });
    assert.equal((await save(12)).status, 200);
    assert.equal((await save(24)).status, 200);
    const query = new URL('/scores.json', database);
    query.search = new URLSearchParams({ ns: project + '-default-rtdb', orderBy: '"score"', equalTo: '24' });
    assert.equal((await (await fetch(query)).json())[user.localId].score, 24);
    assert.ok([401, 403].includes((await save(12)).status));
    assert.equal((await (await record(user.localId, user.idToken)).json()).score, 24);
});

test('personal record belongs to the player and can only increase', async t => {
    const a = await guest();
    const b = await guest();
    const name = '손님 ' + a.localId.slice(0, 6);
    const save = (score, extra = {}) => record(a.localId, a.idToken, 'PUT', { name, score, ...extra });
    for (const score of [0, 7, 7, 14]) assert.equal((await save(score)).status, 200);
    const denied = [
        ['lower score', () => save(13)], ['negative score', () => save(-1)],
        ['fractional score', () => save(15.5)], ['score string', () => save('17')],
        ['integer outside exact Web range', () => save(Number.MAX_SAFE_INTEGER + 1)],
        ['empty guest name', () => save(16, { name: '' })], ['extra field', () => save(16, { other: true })],
        ['another player', () => record(a.localId, b.idToken, 'PUT', { name, score: 20 })],
        ['signed out', () => record(a.localId, null, 'PUT', { name, score: 20 })],
        ['deletion', () => record(a.localId, a.idToken, 'DELETE')]
    ];
    for (const [label, run] of denied) {
        await t.test(label, async () => assert.ok([401, 403].includes((await run()).status)));
    }
    const stored = await record(a.localId);
    assert.equal(stored.status, 200);
    assert.deepEqual(await stored.json(), { name, score: 14 });
    assert.equal(await (await record(b.localId, b.idToken)).json(), null);
});

test('two guests see the same indexed top ten across existing score records', async () => {
    const players = [];
    for (let i = 0; i < 12; i++) {
        const player = await guest();
        const score = 100 + i;
        const response = await record(player.localId, player.idToken, 'PUT', { name: 'Guest ' + i, score });
        assert.equal(response.status, 200);
        players.push(player);
    }
    async function topTen(token) {
        const url = new URL('/scores.json', database);
        url.search = new URLSearchParams({ ns: project + '-default-rtdb', orderBy: '"score"', limitToLast: '10' });
        if (token) url.searchParams.set('auth', token);
        const response = await fetch(url);
        assert.equal(response.status, 200, 'score index is available');
        return response.json();
    }
    const board = await topTen(players[0].idToken);
    assert.deepEqual(board, await topTen(players[11].idToken));
    assert.deepEqual(board, await topTen());
    assert.equal(Object.keys(board).length, 10);
    assert.equal(board[players[0].localId], undefined);
    assert.deepEqual((await (await record(players[0].localId)).json()).score, 100);
    assert.deepEqual(Object.values(board).map(row => row.score).sort((a,b) => b-a), [111,110,109,108,107,106,105,104,103,102]);
});

test('an existing guest links Google on its own UID and a second device reads the same score', async () => {
    const first = await guest();
    const other = await guest();
    assert.equal((await record(first.localId,first.idToken,'PUT',{ name:'손님 '+first.localId.slice(0,6), score:37 })).status,200);
    // The official local Auth emulator accepts JSON profile fixtures for manual IdP flows.
    // emulator() above requires loopback and these fixtures never go to an external identity provider.
    const credential = JSON.stringify({sub:'google-qa-account',name:'테스트 유저',email:'player@example.test',email_verified:true});
    async function signIn(guestToken) {
        const exchange = {postBody:new URLSearchParams({providerId:'google.com',id_token:credential}).toString(),
            requestUri:'http://localhost/',returnSecureToken:true};
        if (guestToken) exchange.idToken=guestToken;
        return fetch(auth+'/identitytoolkit.googleapis.com/v1/accounts:signInWithIdp?key=local-test',{
            method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(exchange)
        });
    }
    const result = await signIn(first.idToken);
    assert.equal(result.status,200);
    const linked=await result.json();
    assert.equal(linked.localId,first.localId);
    assert.equal(linked.providerId,'google.com');
    assert.equal(linked.displayName,'테스트 유저');
    const progress = (token, method='GET', value) => record(linked.localId, token, method, value, 'progress');
    assert.equal((await progress(linked.idToken, 'PATCH', { circle1:true, hex1:true })).status, 200);
    assert.equal((await record(first.localId,linked.idToken,'PATCH',{name:linked.displayName})).status,200);
    const second=await signIn();
    assert.equal(second.status,200);
    const returned=await second.json();
    assert.equal(returned.localId,linked.localId);
    assert.deepEqual(await (await progress(returned.idToken)).json(), {circle1:true, hex1:true});
    const writes = await Promise.all([
        progress(linked.idToken,'PATCH',{circle1:true,circle2:true}),
        progress(returned.idToken,'PATCH',{hex1:true,hex2:true})
    ]);
    assert.ok(writes.every(r=>r.status===200));
    assert.equal((await progress(returned.idToken,'PATCH',{tutorial:true,fever:true})).status,200);
    assert.equal((await progress(linked.idToken,'PATCH',{circle1:true})).status,200);
    assert.deepEqual(await (await progress(linked.idToken)).json(),{
        circle1:true,circle2:true,hex1:true,hex2:true,tutorial:true,fever:true
    });
    assert.deepEqual(await (await record(returned.localId,returned.idToken)).json(),{name:'테스트 유저',score:37});
    const collision=await signIn(other.idToken);
    assert.equal(collision.status,400);
    assert.match((await collision.json()).error.message,/FEDERATED_USER_ID_ALREADY_LINKED|EMAIL_EXISTS/);
    assert.equal(await (await record(other.localId,other.idToken)).json(),null);
    const lookup=await fetch(auth+'/identitytoolkit.googleapis.com/v1/accounts:lookup?key=local-test',{
        method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({idToken:linked.idToken})
    });
    assert.equal(lookup.status,200);
    assert.ok((await lookup.json()).users[0].providerUserInfo.some(entry=>entry.providerId==='google.com'));
});

test('tutorial milestones are private, append-only, and keep completion tied to both objectives', async t => {
    const player=await guest(), stranger=await guest();
    const progress=(token,method='GET',body) => record(player.localId,token,method,body,'progress');
    assert.equal((await progress(player.idToken,'PATCH',{circle1:true})).status,200);
    for (const [name,call] of [
        ['other player read',()=>progress(stranger.idToken)],
        ['public read',()=>progress(null)],
        ['other player write',()=>progress(stranger.idToken,'PATCH',{fever:true})],
        ['missing first win',()=>progress(player.idToken,'PATCH',{hex2:true})],
        ['incomplete checklist',()=>progress(player.idToken,'PATCH',{tutorial:true})],
        ['unrecognized milestone',()=>progress(player.idToken,'PATCH',{mystery:true})],
        ['undo',()=>progress(player.idToken,'PATCH',{circle1:false})],
        ['remove milestone',()=>progress(player.idToken,'PATCH',{circle1:null})],
        ['replace whole progress',()=>progress(player.idToken,'PUT',{fever:true})],
        ['remove whole progress',()=>progress(player.idToken,'DELETE')]
    ]) {
        await t.test(name,async()=>assert.ok([401,403].includes((await call()).status)));
    }
    assert.deepEqual(await (await progress(player.idToken)).json(),{circle1:true});
});
