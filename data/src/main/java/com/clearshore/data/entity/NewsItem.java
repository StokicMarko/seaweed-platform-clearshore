package com.clearshore.data.entity;

import jakarta.persistence.CascadeType;
import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.OneToMany;
import jakarta.persistence.OrderBy;
import jakarta.persistence.Table;

import java.time.Instant;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.HashSet;
import java.util.Set;

@Entity
@Table(name = "news_item")
public class NewsItem {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)
  private int id;

  private String titleEn;
  private String titleEs;
  private String titleFr;

  @Column(name = "text_en")
  private String textEn;
  @Column(name = "text_es")
  private String textEs;
  @Column(name = "text_fr")
  private String textFr;

  // 0 to many files. They are saved and deleted with the news item.
  @OneToMany(mappedBy = "newsItem", cascade = CascadeType.ALL, orphanRemoval = true)
  @OrderBy("id")
  private List<MediaFile> files = new ArrayList<>();

  private Instant publishedAt;
  private Instant updatedAt;

  // Id of the approved request. Unique, so a repeated create cannot make a second item.
  @Column(name = "source_request_id")
  private Integer sourceRequestId;

  protected NewsItem() {
  }

  public NewsItem(String titleEn, String titleEs, String titleFr,
      String textEn, String textEs, String textFr, int sourceRequestId) {
    this.titleEn = titleEn;
    this.titleEs = titleEs;
    this.titleFr = titleFr;
    this.textEn = textEn;
    this.textEs = textEs;
    this.textFr = textFr;
    this.sourceRequestId = sourceRequestId;
    this.publishedAt = Instant.now();
    this.updatedAt = publishedAt;
  }

  public void addFile(String originalFileName, String storedFileName, String contentType) {
    if (storedFileName == null || storedFileName.isBlank()) {
      throw new IllegalArgumentException("A news file needs a stored file name");
    }
    files.add(new MediaFile(originalFileName, storedFileName, contentType, this));
  }

  // Replaces the data and the file list. The files given are the ones to keep plus the new ones.
  // A file that is already linked stays as it is (its stored name is unique), a missing one loses its link,
  // and a new one gets a link. The stored files are deleted by the .NET server, not here.
  public void update(String titleEn, String titleEs, String titleFr,
      String textEn, String textEs, String textFr,
      List<String[]> newFiles) { // each entry: {originalFileName, storedFileName, contentType}
    Set<String> wanted = new HashSet<>();
    for (String[] file : newFiles) {
      if (file[1] == null || file[1].isBlank()) {
        throw new IllegalArgumentException("A news file needs a stored file name");
      }
      if (!wanted.add(file[1])) {
        throw new IllegalArgumentException("A news file is listed twice: " + file[1]);
      }
    }
    this.titleEn = titleEn;
    this.titleEs = titleEs;
    this.titleFr = titleFr;
    this.textEn = textEn;
    this.textEs = textEs;
    this.textFr = textFr;
    this.updatedAt = Instant.now();

    files.removeIf(f -> !wanted.contains(f.getStoredFileName()));
    Set<String> kept = new HashSet<>();
    files.forEach(f -> kept.add(f.getStoredFileName()));
    for (String[] file : newFiles) {
      if (!kept.contains(file[1])) {
        addFile(file[0], file[1], file[2]);
      }
    }
  }

  public int getId() {
    return id;
  }

  public String getTitleEn() {
    return titleEn;
  }

  public String getTitleEs() {
    return titleEs;
  }

  public String getTitleFr() {
    return titleFr;
  }

  public String getTextEn() {
    return textEn;
  }

  public String getTextEs() {
    return textEs;
  }

  public String getTextFr() {
    return textFr;
  }

  public List<MediaFile> getFiles() {
    return Collections.unmodifiableList(files);
  }

  public Instant getPublishedAt() {
    return publishedAt;
  }

  public Instant getUpdatedAt() {
    return updatedAt;
  }

  public Integer getSourceRequestId() {
    return sourceRequestId;
  }
}