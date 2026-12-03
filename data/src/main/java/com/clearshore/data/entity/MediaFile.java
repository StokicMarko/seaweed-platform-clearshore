package com.clearshore.data.entity;

import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.OneToOne;
import jakarta.persistence.Table;

// A file belongs to one media item OR one news item, never both (the schema CHECK enforces it).
@Entity
@Table(name = "media_file")
public class MediaFile {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private int id;

    private String originalFileName;
    private String storedFileName;
    private String contentType;

    // Which media item this file belongs to (column media_item_id).
    @OneToOne
    @JoinColumn(name = "media_item_id")
    private MediaItem mediaItem;

    // Which news item this file belongs to (column news_item_id).
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "news_item_id")
    private NewsItem newsItem;


    protected MediaFile() {
    }

    // Package-private: only MediaItem creates its own file.
    MediaFile(String originalFileName, String storedFileName, String contentType, MediaItem mediaItem) {
        this.originalFileName = originalFileName;
        this.storedFileName = storedFileName;
        this.contentType = contentType;
        this.mediaItem = mediaItem;
    }

    // Package-private: only NewsItem creates its own files.
    MediaFile(String originalFileName, String storedFileName, String contentType, NewsItem newsItem) {
        this.originalFileName = originalFileName;
        this.storedFileName = storedFileName;
        this.contentType = contentType;
        this.newsItem = newsItem;
    }

    public String getOriginalFileName() {
        return originalFileName;
    }

    public String getStoredFileName() {
        return storedFileName;
    }

    public String getContentType() {
        return contentType;
    }

    void replace(String originalFileName, String storedFileName, String contentType) {
        this.originalFileName = originalFileName;
        this.storedFileName = storedFileName;
        this.contentType = contentType;
    }
}