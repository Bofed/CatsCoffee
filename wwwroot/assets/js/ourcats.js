// OurCats modal logic + donations + cat discussions (forum) in the same modal.
// Depends on API:
//   GET  /api/cats
//   GET  /api/cats/{catKey}/posts
//   POST /api/cats/{catKey}/posts
//   GET  /api/cat-posts/{postId}
//   POST /api/cat-posts/{postId}/comments

(() => {
    // -------------------------
    // State
    // -------------------------
    let catsInfo = {};          // { [catKey]: { key,name,img,age,color,features,likes,btn } }
    let lastCatKey = null;      // currently opened cat key
    let lastModalContent = '';  // for simple "back" to passport

    // -------------------------
    // Utils
    // -------------------------
    function esc(s) {
        return String(s ?? '')
            .replaceAll('&', '&amp;')
            .replaceAll('<', '&lt;')
            .replaceAll('>', '&gt;')
            .replaceAll('"', '&quot;')
            .replaceAll("'", '&#039;');
    }

    function fmtUk(iso) {
        if (!iso) return '—';
        const d = new Date(iso);
        if (Number.isNaN(d.getTime())) return '—';
        return d.toLocaleString('uk-UA');
    }

    function $(id) {
        return document.getElementById(id);
    }

    function getModal() {
        return $('cat-modal');
    }

    function getModalInner() {
        return $('cat-modal-inner');
    }

    function showModal() {
        const modal = getModal();
        if (modal) modal.style.display = 'flex';
    }

    function closeModal() {
        const modal = getModal();
        if (modal) modal.style.display = 'none';
    }

    // -------------------------
    // API
    // -------------------------
    async function loadCats() {
        const res = await fetch('/api/cats', { cache: 'no-store' });
        if (!res.ok) throw new Error('Failed to load cats: ' + res.status);

        const cats = await res.json();
        catsInfo = Object.fromEntries((cats || []).map(c => [c.key, c]));
    }

    async function apiGetCatPosts(catKey) {
        const res = await fetch(`/api/cats/${encodeURIComponent(catKey)}/posts`, {
            credentials: 'include',
            cache: 'no-store'
        });
        if (!res.ok) throw new Error('GET posts failed: ' + res.status);
        return await res.json();
    }

    async function apiCreateCatPost(catKey, title, text) {
        const res = await fetch(`/api/cats/${encodeURIComponent(catKey)}/posts`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'include',
            body: JSON.stringify({ title, text })
        });

        if (res.status === 401) return { unauthorized: true };

        if (!res.ok) {
            const t = await res.text().catch(() => '');
            throw new Error(t || ('POST post failed: ' + res.status));
        }
        return await res.json();
    }

    async function apiGetPost(postId) {
        const res = await fetch(`/api/cat-posts/${postId}`, {
            credentials: 'include',
            cache: 'no-store'
        });
        if (!res.ok) throw new Error('GET post failed: ' + res.status);
        return await res.json();
    }

    async function apiAddComment(postId, text) {
        const res = await fetch(`/api/cat-posts/${postId}/comments`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'include',
            body: JSON.stringify({ text })
        });

        if (res.status === 401) return { unauthorized: true };

        if (!res.ok) {
            const t = await res.text().catch(() => '');
            throw new Error(t || ('POST comment failed: ' + res.status));
        }
        return await res.json();
    }

    // -------------------------
    // Renderers
    // -------------------------
    function renderPassport(catKey) {
        const info = catsInfo[catKey];
        if (!info) return;

        const inner = getModalInner();
        if (!inner) return;

        inner.innerHTML = `
      <div class="cat-passport">
        <div class ="cat-passport-without-buttons">
            <div class="cat-passport-photo">
              <img src="${esc(info.img)}" alt="${esc(info.name)}">
            </div>

            <div class="cat-passport-info">
                  <h3 class="cat-passport-name">${esc(info.name)}</h3>

                  <div class="cat-passport-row">
                    <span class="label">Вік:</span>
                    <span class="value">${esc(info.age || 'невідомо')}</span>
                  </div>

                  <div class="cat-passport-row">
                    <span class="label">Колір шерсті:</span>
                    <span class="value">${esc(info.color || '—')}</span>
                  </div>

                  <div class="cat-passport-row">
                    <span class="label">Особливості:</span>
                    <span class="value">${esc(info.features || '—')}</span>
                  </div>

                  <div class="cat-passport-row">
                    <span class="label">Що полюбляє:</span>
                    <span class="value">${esc(info.likes || '—')}</span>
                  </div>
                 </div>
            </div>

             <div class="cat-modal-actions">
                <button class="cat-modal-btn cat-modal-btn-main" type="button">
                  ${esc(info.btn || 'Підтримати котика >')}
                </button>

                <button class="cat-modal-btn cat-modal-btn-discuss" type="button">
                  Додати коментар
                </button>
             </div>
      </div>
    `;
    }

    function renderDonateBlock() {
        return `
      <div class="donate-block">
        <h3>Підтримати цього котика</h3>

        <p class="donate-text">
          Ви можете переказати будь-яку суму за реквізитами:
        </p>

        <div class="donate-card-wrapper">
          <span class="donate-card-label">IBAN</span>
          <div class="donate-card" id="donate-iban">
            UA583220010000026200312743140
          </div>
          <button class="donate-copy-btn" type="button">Скопіювати</button>
        </div>

        <p class="donate-text">
          Або відскануйте QR‑код:
        </p>

        <div class="donate-qr-wrapper">
          <img src="/assets/img/monobank.jpg"
               alt="QR Monobank"
               class="donate-qr">
        </div>

        <p class="donate-text donate-thanks">
          Дякуємо за вашу доброту!
        </p>

        <button class="cat-modal-back" type="button">Назад до паспорта</button>
      </div>
    `;
    }

    function renderDiscussHome(catKey, posts) {
        const info = catsInfo[catKey];
        const name = info?.name || catKey;

        const postsHtml = (posts?.length)
            ? posts.map(p => `
      <div class="cat-post-card">
        <button type="button" class="cat-post-open" data-post-id="${esc(p.id)}">
          <div class="cat-post-card-title">${esc(p.title)}</div>
          <div class="cat-post-card-meta">
            <span>${esc(p.authorLogin || 'user')}</span>
            <span>·</span>
            <span>${esc(fmtUk(p.createdAtUtc))}</span>
            <span>·</span>
            <span>${esc(p.commentsCount ?? 0)} ком.</span>
          </div>
        </button>

        <button type="button"
                class="cat-post-delete"
                data-post-delete="${esc(p.id)}">
          ✕
        </button>
      </div>
    `).join('')
            : `<div class="cat-posts-empty">Поки що немає тем. Створи першу!</div>`;

        return `
              <div class="cat-discuss" data-cat-key="${esc(catKey)}">

                <div class="cat-discuss-header">
                  <button type="button" class="cat-discuss-back">← Назад</button>

                  <div class="cat-discuss-heading">
                  </br></br></br>
                    <div class="cat-discuss-title">Обговорення</div>
                    <div class="cat-discuss-subtitle">${esc(name)}</div>
                  </div>
                </div>

                <div class="cat-discuss-actions">
                  <button type="button" class="cat-discuss-new">+ Створити тему</button>
                </div>

                <form class="cat-discuss-form" style="display:none">
                  <input class="cat-discuss-input" name="title" maxlength="120" placeholder="Заголовок" required />
                  <textarea class="cat-discuss-textarea" name="text" maxlength="2000" placeholder="Текст" required></textarea>

                  <div class="cat-discuss-form-row">
                    <button type="submit" class="cat-discuss-submit">Опублікувати</button>
                    <button type="button" class="cat-discuss-cancel">Скасувати</button>
                  </div>

                  <div class="cat-discuss-msg" style="display:none"></div>
                </form>

                <div class="cat-posts">${postsHtml}</div>
              </div>
            `;
    }

    function renderDiscussThread(post, comments) {
        const commentsHtml = (comments?.length)
            ? comments.map(c => `
      <div class="cat-comment">
        <div class="cat-comment-header">
          <div class="cat-comment-meta">
            ${esc(c.authorLogin || 'user')} · ${esc(fmtUk(c.createdAtUtc))}
          </div>

          <button type="button"
                  class="cat-comment-delete"
                  data-comment-delete="${esc(c.id)}">
            ✕
          </button>
        </div>

        <div class="cat-comment-text">${esc(c.text || '')}</div>
      </div>
    `).join('')
            : `<div class="cat-posts-empty">Коментарів ще немає.</div>`;

        return `
      <div class="cat-thread" data-post-id="${esc(post?.id)}" data-cat-key="${esc(post?.catKey)}">
        <div class="cat-discuss-top">
          <button type="button" class="cat-thread-back">← До тем</button>
          <div class="cat-discuss-title">${esc(post?.title || 'Тема')}</div>
        </div>

        <div class="cat-thread-post">
          <div class="cat-thread-meta">
            ${esc(post?.authorLogin || 'user')} · ${esc(fmtUk(post?.createdAtUtc))}
          </div>
          <div class="cat-thread-text">${esc(post?.text || '')}</div>
        </div>

        <div class="cat-thread-comments">
          ${commentsHtml}
        </div>

        <form class="cat-comment-form">
          <textarea name="text" maxlength="800" placeholder="Написати коментар..." required></textarea>
          <div class="cat-comment-row">
            <button type="submit">Надіслати</button>
          </div>
          <div class="cat-discuss-msg" style="display:none"></div>
        </form>
      </div>
    `;
    }

    // -------------------------
    // Discuss navigation
    // -------------------------
    function setInlineMsg(rootEl, text, isError = false) {
        const msg = rootEl?.querySelector?.('.cat-discuss-msg');
        if (!msg) return;
        msg.textContent = text || '';
        msg.style.display = text ? 'block' : 'none';
        msg.style.color = isError ? '#b00020' : '#1b5e20';
    }

    async function openDiscuss(catKey) {
        const inner = getModalInner();
        if (!inner) return;

        lastModalContent = inner.innerHTML;
        inner.innerHTML = `<div class="cat-posts-empty">Завантаження...</div>`;

        try {
            const data = await apiGetCatPosts(catKey);
            inner.innerHTML = renderDiscussHome(catKey, data.posts || []);
        } catch (e) {
            console.error(e);
            inner.innerHTML = `
        <div class="cat-posts-empty">Помилка завантаження обговорень.</div>
        <button type="button" class="cat-discuss-back">← Назад</button>
      `;
        }
    }

    async function openThread(postId) {
        const inner = getModalInner();
        if (!inner) return;

        inner.innerHTML = `<div class="cat-posts-empty">Завантаження...</div>`;

        try {
            const data = await apiGetPost(postId);
            inner.innerHTML = renderDiscussThread(data.post, data.comments || []);
        } catch (e) {
            console.error(e);
            inner.innerHTML = `<div class="cat-posts-empty">Помилка завантаження теми.</div>`;
        }
    }

    // -------------------------
    // Bindings
    // -------------------------
    function bindCardClicks() {
        document.querySelectorAll('.cat-card').forEach(card => {
            card.addEventListener('click', () => {
                const catKey = card.dataset.cat;
                if (!catKey || !catsInfo[catKey]) return;

                lastCatKey = catKey;
                renderPassport(catKey);
                showModal();
            });
        });
    }

    function bindCloseActions() {
        // close button inside modal markup (outside inner)
        const closeBtn = document.querySelector('.cat-modal-close');
        closeBtn?.addEventListener('click', closeModal);

        // click on backdrop
        const modal = getModal();
        modal?.addEventListener('click', (e) => {
            if (e.target === modal) closeModal();
        });

        // ESC
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') closeModal();
        });
    }

    function bindModalInnerActions() {
        const modalInner = getModalInner();
        if (!modalInner) return;

        // Click delegation
        modalInner.addEventListener('click', async (e) => {
            const target = e.target;

            // Discuss button on passport
            if (target?.classList?.contains('cat-modal-btn-discuss')) {
                if (!lastCatKey) return;
                await openDiscuss(lastCatKey);
                return;
            }

            // Donate button on passport
            if (target?.classList?.contains('cat-modal-btn-main')) {
                lastModalContent = modalInner.innerHTML;
                modalInner.innerHTML = renderDonateBlock();
                return;
            }

            // Copy IBAN
            if (target?.classList?.contains('donate-copy-btn')) {
                const ibanEl = $('donate-iban');
                const iban = (ibanEl?.textContent || '').trim();
                if (!iban) return;

                try {
                    await navigator.clipboard?.writeText(iban);
                    target.textContent = 'Скопійовано';
                } catch {
                    target.textContent = 'Помилка';
                } finally {
                    setTimeout(() => { target.textContent = 'Скопіювати'; }, 1500);
                }
                return;
            }

            // Back to passport from donate
            if (target?.classList?.contains('cat-modal-back')) {
                if (lastModalContent) modalInner.innerHTML = lastModalContent;
                return;
            }

            // Back to passport from discuss
            if (target?.classList?.contains('cat-discuss-back')) {
                if (lastModalContent) modalInner.innerHTML = lastModalContent;
                return;
            }

            // Back to topics list from thread
            if (target?.classList?.contains('cat-thread-back')) {
                if (!lastCatKey) return;
                await openDiscuss(lastCatKey);
                return;
            }

            // Show "new topic" form
            if (target?.classList?.contains('cat-discuss-new')) {
                const form = modalInner.querySelector('form.cat-discuss-form');
                if (form) form.style.display = 'grid';
                return;
            }

            // Cancel new topic form
            if (target?.classList?.contains('cat-discuss-cancel')) {
                const form = modalInner.querySelector('form.cat-discuss-form');
                if (form) form.style.display = 'none';
                return;
            }

            // Delete post
            const deletePostBtn = target?.closest?.('.cat-post-delete');
            if (deletePostBtn) {
                const postId = deletePostBtn.dataset.postDelete;
                if (!postId) return;

                if (!confirm('Видалити цю тему?')) return;

                try {
                    const r = await apiDeletePost(postId);

                    if (r.unauthorized) {
                        window.location.href = '/pages/login.html';
                        return;
                    }

                    if (r.forbidden) {
                        alert('У вас немає прав видаляти цю тему.');
                        return;
                    }

                    if (lastCatKey) {
                        await openDiscuss(lastCatKey);
                    }
                } catch (err) {
                    console.error(err);
                    alert(err?.message || 'Помилка видалення теми.');
                }

                return;
            }

            // Delete comment
            const deleteCommentBtn = target?.closest?.('.cat-comment-delete');
            if (deleteCommentBtn) {
                const commentId = deleteCommentBtn.dataset.commentDelete;
                if (!commentId) return;

                if (!confirm('Видалити цей коментар?')) return;

                const thread = modalInner.querySelector('.cat-thread');
                const postId = thread?.dataset?.postId;

                try {
                    const r = await apiDeleteComment(commentId);

                    if (r.unauthorized) {
                        window.location.href = '/pages/login.html';
                        return;
                    }

                    if (r.forbidden) {
                        alert('У вас немає прав видаляти цей коментар.');
                        return;
                    }

                    if (postId) {
                        await openThread(postId);
                    }
                } catch (err) {
                    console.error(err);
                    alert(err?.message || 'Помилка видалення коментаря.');
                }

                return;
            }

            // Open thread
            const postOpen = target?.closest?.('.cat-post-open');
            if (postOpen) {
                const pid = postOpen.dataset.postId;
                if (pid) await openThread(pid);
                return;
            }
        });

        // Submit delegation
        modalInner.addEventListener('submit', async (e) => {
            const form = e.target;
            if (!(form instanceof HTMLFormElement)) return;

            // Create topic
            if (form.classList.contains('cat-discuss-form')) {
                e.preventDefault();

                if (!lastCatKey) return;

                const title = form.querySelector('input[name="title"]')?.value?.trim();
                const text = form.querySelector('textarea[name="text"]')?.value?.trim();

                if (!title || !text) {
                    setInlineMsg(form, 'Заповніть заголовок і текст.', true);
                    return;
                }

                try {
                    setInlineMsg(form, 'Публікація...');
                    const r = await apiCreateCatPost(lastCatKey, title, text);

                    if (r.unauthorized) {
                        window.location.href = '/pages/login.html';
                        return;
                    }

                    await openDiscuss(lastCatKey);
                } catch (err) {
                    console.error(err);
                    setInlineMsg(form, err?.message || 'Помилка.', true);
                }

                return;
            }

            // Add comment
            if (form.classList.contains('cat-comment-form')) {
                e.preventDefault();

                const thread = modalInner.querySelector('.cat-thread');
                const postId = thread?.dataset?.postId;

                if (!postId) {
                    setInlineMsg(form, 'Не знайдено тему.', true);
                    return;
                }

                const textarea = form.querySelector('textarea[name="text"]');
                const text = textarea?.value?.trim();

                if (!text) {
                    setInlineMsg(form, 'Напишіть коментар.', true);
                    return;
                }

                try {
                    setInlineMsg(form, 'Надсилання...');
                    const r = await apiAddComment(postId, text);

                    if (r.unauthorized) {
                        window.location.href = '/pages/login.html';
                        return;
                    }

                    await openThread(postId);
                } catch (err) {
                    console.error(err);
                    setInlineMsg(form, err?.message || 'Помилка.', true);
                }

                return;
            }
        });
    }

    // -------------------------
    // Boot
    // -------------------------
    function showLoadError(err) {
        console.error(err);
    }

    async function apiDeletePost(postId) {
        const res = await fetch(`/api/cat-posts/${encodeURIComponent(postId)}`, {
            method: 'DELETE',
            credentials: 'include'
        });

        if (res.status === 401) return { unauthorized: true };
        if (res.status === 403) return { forbidden: true };

        if (!res.ok) throw new Error('Delete post failed: ' + res.status);

        return { ok: true };
    }

    async function apiDeleteComment(commentId) {
        const res = await fetch(`/api/cat-post-comments/${encodeURIComponent(commentId)}`, {
            method: 'DELETE',
            credentials: 'include'
        });

        if (res.status === 401) return { unauthorized: true };
        if (res.status === 403) return { forbidden: true };

        if (!res.ok) throw new Error('Delete comment failed: ' + res.status);

        return { ok: true };
    }

    document.addEventListener('DOMContentLoaded', async () => {
        try {
            await loadCats();
        } catch (err) {
            showLoadError(err);
            catsInfo = {};
        }

        bindCardClicks();
        bindCloseActions();
        bindModalInnerActions();
    });
})();