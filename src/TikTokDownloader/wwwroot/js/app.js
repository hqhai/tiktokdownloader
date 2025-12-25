// API Base URL - tự động detect server URL
// Nếu chạy qua server dùng '/api', nếu mở file trực tiếp dùng full URL
const API_BASE = (window.location.protocol === 'file:')
    ? 'http://localhost:5000/api'
    : '/api';

// State
let currentTab = 'download';

// DOM Elements
const elements = {
    // Tabs
    tabs: document.querySelectorAll('.tab-btn'),
    tabContents: document.querySelectorAll('.tab-content'),

    // Download tab
    urlInput: document.getElementById('urlInput'),
    pasteBtn: document.getElementById('pasteBtn'),
    downloadBtn: document.getElementById('downloadBtn'),
    resultSection: document.getElementById('resultSection'),
    errorSection: document.getElementById('errorSection'),
    closeResult: document.getElementById('closeResult'),
    videoThumbnail: document.getElementById('videoThumbnail'),
    downloadLink: document.getElementById('downloadLink'),
    videoAuthor: document.getElementById('videoAuthor'),
    videoDesc: document.getElementById('videoDesc'),
    errorMessage: document.getElementById('errorMessage'),

    // Batch tab
    batchUrlsInput: document.getElementById('batchUrlsInput'),
    batchDownloadBtn: document.getElementById('batchDownloadBtn'),
    clearBatchBtn: document.getElementById('clearBatchBtn'),
    pasteBatchBtn: document.getElementById('pasteBatchBtn'),
    batchResults: document.getElementById('batchResults'),

    // History tab
    historyList: document.getElementById('historyList'),
    clearHistoryBtn: document.getElementById('clearHistoryBtn')
};

// TikTok URL validation
const TIKTOK_URL_PATTERN = /tiktok\.com/i;

// Initialize
function init() {
    setupTabs();
    setupDownloadTab();
    setupBatchTab();
    setupHistoryTab();
    loadHistory();
}

// Tab handling
function setupTabs() {
    elements.tabs.forEach(tab => {
        tab.addEventListener('click', () => {
            const tabName = tab.dataset.tab;
            switchTab(tabName);
        });
    });
}

function switchTab(tabName) {
    currentTab = tabName;

    // Update tab buttons
    elements.tabs.forEach(tab => {
        tab.classList.toggle('active', tab.dataset.tab === tabName);
    });

    // Update tab contents
    elements.tabContents.forEach(content => {
        content.classList.toggle('active', content.id === `${tabName}-tab`);
    });

    // Load history when switching to history tab
    if (tabName === 'history') {
        loadHistory();
    }
}

// Download Tab
function setupDownloadTab() {
    elements.pasteBtn.addEventListener('click', async () => {
        try {
            const text = await navigator.clipboard.readText();
            elements.urlInput.value = text;
        } catch (err) {
            console.error('Failed to read clipboard:', err);
        }
    });

    elements.downloadBtn.addEventListener('click', handleDownload);
    elements.closeResult.addEventListener('click', hideResult);

    elements.urlInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter') {
            handleDownload();
        }
    });
}

async function handleDownload() {
    const url = elements.urlInput.value.trim();
    const saveToServer = document.getElementById('saveToServer').checked;

    if (!url) {
        showError('Vui lòng nhập link TikTok');
        return;
    }

    if (!TIKTOK_URL_PATTERN.test(url)) {
        showError('URL không hợp lệ. Vui lòng nhập link TikTok.');
        return;
    }

    setLoading(true);
    hideResult();
    hideError();

    try {
        const response = await fetch(`${API_BASE}/download`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ url, saveToServer })
        });

        const data = await response.json();

        if (data.success && data.videoInfo) {
            showResult(data.videoInfo, data);
            elements.urlInput.value = '';
        } else {
            showError(data.message || 'Không thể tải video. Vui lòng thử lại.');
        }
    } catch (err) {
        console.error('Download error:', err);
        showError('Có lỗi xảy ra. Vui lòng thử lại sau.');
    } finally {
        setLoading(false);
    }
}

function showResult(videoInfo, responseData) {
    elements.videoThumbnail.src = videoInfo.thumbnailUrl || 'data:image/svg+xml,%3Csvg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="%23333"%3E%3Crect width="24" height="24"/%3E%3C/svg%3E';

    // Fix video URL if it's a relative path
    let videoUrl = videoInfo.videoUrl;
    if (videoUrl && !videoUrl.startsWith('http')) {
        videoUrl = 'https://www.tiktok.com' + videoUrl.replace(/\\\//g, '/');
    }
    elements.downloadLink.href = videoUrl;

    elements.videoAuthor.textContent = videoInfo.author ? `@${videoInfo.author}` : '';

    // Show save status if saved to server
    let desc = videoInfo.description || 'Không có mô tả';
    if (responseData && responseData.savedVideoId) {
        desc += '\n\n✅ Đã lưu vào server: ' + (responseData.savedFilePath || 'ID: ' + responseData.savedVideoId);
    }
    elements.videoDesc.textContent = desc;

    elements.resultSection.style.display = 'block';
}

function hideResult() {
    elements.resultSection.style.display = 'none';
}

function showError(message) {
    elements.errorMessage.textContent = message;
    elements.errorSection.style.display = 'block';
}

function hideError() {
    elements.errorSection.style.display = 'none';
}

function setLoading(loading) {
    const btnText = elements.downloadBtn.querySelector('.btn-text');
    const btnLoader = elements.downloadBtn.querySelector('.btn-loader');

    elements.downloadBtn.disabled = loading;
    btnText.style.display = loading ? 'none' : 'inline';
    btnLoader.style.display = loading ? 'flex' : 'none';
}

// Batch Tab
function setupBatchTab() {
    elements.clearBatchBtn.addEventListener('click', () => {
        elements.batchUrlsInput.value = '';
        elements.batchResults.style.display = 'none';
    });

    elements.pasteBatchBtn.addEventListener('click', async () => {
        try {
            const text = await navigator.clipboard.readText();
            elements.batchUrlsInput.value = text;
        } catch (err) {
            console.error('Failed to read clipboard:', err);
        }
    });

    elements.batchDownloadBtn.addEventListener('click', handleBatchDownload);
}

async function handleBatchDownload() {
    const text = elements.batchUrlsInput.value.trim();

    if (!text) {
        return;
    }

    const urls = text.split('\n')
        .map(u => u.trim())
        .filter(u => u && TIKTOK_URL_PATTERN.test(u));

    if (urls.length === 0) {
        alert('Không tìm thấy link TikTok hợp lệ nào.');
        return;
    }

    setBatchLoading(true);
    elements.batchResults.innerHTML = '';
    elements.batchResults.style.display = 'none';

    try {
        const response = await fetch(`${API_BASE}/download/batch`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ urls })
        });

        const data = await response.json();

        showBatchResults(data.results);
    } catch (err) {
        console.error('Batch download error:', err);
        alert('Có lỗi xảy ra. Vui lòng thử lại sau.');
    } finally {
        setBatchLoading(false);
    }
}

function showBatchResults(results) {
    if (!results || results.length === 0) {
        return;
    }

    elements.batchResults.innerHTML = '';

    results.forEach(result => {
        const item = document.createElement('div');
        item.className = `batch-result-item ${result.success ? 'success' : 'error'}`;

        const icon = result.success
            ? '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"></polyline></svg>'
            : '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="6" x2="6" y2="18"></line><line x1="6" y1="6" x2="18" y2="18"></line></svg>';

        let actionsHtml = '';
        if (result.success && result.videoInfo) {
            actionsHtml = `
                <div class="batch-result-actions">
                    <a href="${result.videoInfo.videoUrl}" class="btn btn-success" download>
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="7 10 12 15 17 10"></polyline><line x1="12" y1="15" x2="12" y2="3"></line></svg>
                        Tải
                    </a>
                </div>
            `;
        }

        item.innerHTML = `
            <div class="batch-result-icon">${icon}</div>
            <div class="batch-result-content">
                <div class="batch-result-url">${escapeHtml(result.url)}</div>
                <div class="batch-result-message">${escapeHtml(result.message || (result.success ? 'Thành công' : 'Thất bại'))}</div>
            </div>
            ${actionsHtml}
        `;

        elements.batchResults.appendChild(item);
    });

    elements.batchResults.style.display = 'block';
}

function setBatchLoading(loading) {
    const btnText = elements.batchDownloadBtn.querySelector('.btn-text');
    const btnLoader = elements.batchDownloadBtn.querySelector('.btn-loader');

    elements.batchDownloadBtn.disabled = loading;
    btnText.style.display = loading ? 'none' : 'inline';
    btnLoader.style.display = loading ? 'flex' : 'none';
}

// History Tab
function setupHistoryTab() {
    elements.clearHistoryBtn.addEventListener('click', async () => {
        if (!confirm('Bạn có chắc muốn xóa toàn bộ lịch sử?')) {
            return;
        }

        try {
            await fetch(`${API_BASE}/history`, { method: 'DELETE' });
            loadHistory();
        } catch (err) {
            console.error('Clear history error:', err);
        }
    });
}

async function loadHistory() {
    try {
        const response = await fetch(`${API_BASE}/history`);
        const history = await response.json();

        renderHistory(history);
    } catch (err) {
        console.error('Load history error:', err);
        elements.historyList.innerHTML = '<p class="empty-state">Không thể tải lịch sử</p>';
    }
}

function renderHistory(history) {
    if (!history || history.length === 0) {
        elements.historyList.innerHTML = '<p class="empty-state">Chưa có lịch sử download</p>';
        return;
    }

    elements.historyList.innerHTML = '';

    history.forEach(item => {
        const div = document.createElement('div');
        div.className = 'history-item';

        const thumbnail = item.thumbnailUrl
            ? `<img src="${escapeHtml(item.thumbnailUrl)}" alt="">`
            : '<div style="width:100%;aspect-ratio:9/16;background:#333;border-radius:8px;"></div>';

        const downloadBtn = item.success
            ? `<a href="${escapeHtml(item.videoUrl)}" class="btn btn-success" download>
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="7 10 12 15 17 10"></polyline><line x1="12" y1="15" x2="12" y2="3"></line></svg>
                Tải
            </a>`
            : '';

        const date = new Date(item.downloadedAt).toLocaleString('vi-VN');

        div.innerHTML = `
            <div class="history-thumbnail">${thumbnail}</div>
            <div class="history-content">
                <div class="history-author">${escapeHtml(item.author ? '@' + item.author : '')}</div>
                <div class="history-desc">${escapeHtml(item.description || 'Không có mô tả')}</div>
                <div class="history-meta">${date}</div>
            </div>
            <div class="history-actions">
                ${downloadBtn}
                <button onclick="deleteHistoryItem(${item.id})">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="6" x2="6" y2="18"></line><line x1="6" y1="6" x2="18" y2="18"></line></svg>
                </button>
            </div>
        `;

        elements.historyList.appendChild(div);
    });
}

async function deleteHistoryItem(id) {
    try {
        await fetch(`${API_BASE}/history/${id}`, { method: 'DELETE' });
        loadHistory();
    } catch (err) {
        console.error('Delete history item error:', err);
    }
}

// Utility functions
function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

// Initialize on DOM ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
