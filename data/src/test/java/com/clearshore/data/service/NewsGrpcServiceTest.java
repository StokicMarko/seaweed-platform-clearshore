package com.clearshore.data.service;

import com.clearshore.data.entity.NewsItem;
import com.clearshore.data.generated.CommonProto;
import com.clearshore.data.generated.NewsProto;
import com.clearshore.data.repository.NewsRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import org.junit.jupiter.api.Test;
import org.springframework.dao.DataIntegrityViolationException;

import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.times;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class NewsGrpcServiceTest {

  private final NewsRepository news = mock(NewsRepository.class);
  private final NewsGrpcService service = new NewsGrpcService(news);

  private static NewsItem item() {
    NewsItem item = new NewsItem("Launch", "Lanzamiento", "Lancement",
        "Body", "Cuerpo", "Corps", 7);
    item.addFile("a.png", "aaa-a.png", "image/png");
    return item;
  }

  private static CommonProto.LocalizedText text(String value) {
    return CommonProto.LocalizedText.newBuilder().setEn(value).setEs(value).setFr(value).build();
  }

  private static NewsProto.MediaFile file(String original, String stored, String type) {
    return NewsProto.MediaFile.newBuilder()
        .setOriginalFileName(original).setStoredFileName(stored).setContentType(type).build();
  }

  private static NewsProto.CreateNewsRequest.Builder createRequest() {
    return NewsProto.CreateNewsRequest.newBuilder()
        .setTitle(text("Launch"))
        .setText(text("Body"))
        .setSourceRequestId(7);
  }

  @Test
  void createStoresTheItemWithAllItsFiles() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.empty());
    when(news.save(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest()
        .addFiles(file("a.png", "aaa-a.png", "image/png"))
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .build(), out);

    assertNull(out.error);
    assertEquals("Launch", out.value.getTitle().getEn());
    assertEquals(2, out.value.getFilesCount());
    assertEquals("aaa-a.png", out.value.getFiles(0).getStoredFileName());
    assertEquals("video/mp4", out.value.getFiles(1).getContentType());
    verify(news).save(any());
  }

  @Test
  void createWithoutFilesGivesAnItemWithNoFiles() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.empty());
    when(news.save(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest().build(), out);

    assertNull(out.error);
    assertEquals(0, out.value.getFilesCount());
  }

  @Test
  void repeatedCreateReturnsTheExistingItemAndSavesNothing() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.of(item()));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest().build(), out);

    assertNull(out.error);
    assertEquals("Launch", out.value.getTitle().getEn());
    assertEquals(1, out.value.getFilesCount());
    verify(news, never()).save(any());
  }

  @Test
  void createReturnsTheWinnerWhenTwoIdenticalCreatesRace() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.empty(), Optional.of(item()));
    when(news.save(any())).thenThrow(new DataIntegrityViolationException("duplicate source_request_id"));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest().build(), out);

    assertNull(out.error);
    assertEquals("aaa-a.png", out.value.getFiles(0).getStoredFileName());
    verify(news, times(2)).findBySourceRequestId(7);
  }

  @Test
  void createRejectsAMissingSourceRequestId() {
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest().setSourceRequestId(0).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(news, never()).save(any());
  }

  @Test
  void createRejectsAMissingTitle() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(NewsProto.CreateNewsRequest.newBuilder()
        .setText(text("Body")).setSourceRequestId(7).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(news, never()).save(any());
  }

  @Test
  void createRejectsAFileWithoutStoredName() {
    when(news.findBySourceRequestId(7)).thenReturn(Optional.empty());
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.create(createRequest().addFiles(file("a.png", "", "image/png")).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(news, never()).save(any());
  }

  @Test
  void getManyReturnsTheItemsWithTheirFiles() {
    when(news.findAllByOrderByPublishedAtDesc()).thenReturn(List.of(item()));
    Recorder<NewsProto.NewsList> out = new Recorder<>();

    service.getMany(Empty.getDefaultInstance(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    assertEquals(1, out.value.getItemsCount());
    assertEquals("a.png", out.value.getItems(0).getFiles(0).getOriginalFileName());
  }
  private static NewsProto.UpdateNewsRequest.Builder updateRequest() {
    return NewsProto.UpdateNewsRequest.newBuilder()
        .setId(5)
        .setTitle(text("New title"))
        .setText(text("New body"));
  }

  @Test
  void getSingleReturnsTheItem() {
    when(news.findById(5)).thenReturn(Optional.of(item()));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.getSingle(NewsProto.NewsId.newBuilder().setId(5).build(), out);

    assertNull(out.error);
    assertEquals("Launch", out.value.getTitle().getEn());
    assertEquals(1, out.value.getFilesCount());
  }

  @Test
  void getSingleGivesNotFoundForAMissingId() {
    when(news.findById(5)).thenReturn(Optional.empty());
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.getSingle(NewsProto.NewsId.newBuilder().setId(5).build(), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
  }

  @Test
  void updateReplacesTitleTextAndFiles() {
    when(news.findById(5)).thenReturn(Optional.of(item()));
    when(news.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest()
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .build(), out);

    assertNull(out.error);
    assertEquals("New title", out.value.getTitle().getEn());
    assertEquals("New body", out.value.getText().getFr());
    assertEquals(1, out.value.getFilesCount());
    assertEquals("bbb-b.mp4", out.value.getFiles(0).getStoredFileName());
    verify(news).saveAndFlush(any());
  }

  @Test
  void updateKeepsTheKeptFilesAndAddsTheNewOnes() {
    when(news.findById(5)).thenReturn(Optional.of(item()));
    when(news.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest()
        .addFiles(file("a.png", "aaa-a.png", "image/png"))
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .build(), out);

    assertNull(out.error);
    assertEquals(2, out.value.getFilesCount());
    assertEquals("aaa-a.png", out.value.getFiles(0).getStoredFileName());
    assertEquals("bbb-b.mp4", out.value.getFiles(1).getStoredFileName());
  }

  @Test
  void updateWithNoFilesRemovesAllFileLinks() {
    when(news.findById(5)).thenReturn(Optional.of(item()));
    when(news.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest().build(), out);

    assertNull(out.error);
    assertEquals(0, out.value.getFilesCount());
  }

  @Test
  void repeatedUpdateGivesTheSameResult() {
    NewsItem stored = item();
    when(news.findById(5)).thenReturn(Optional.of(stored));
    when(news.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
    NewsProto.UpdateNewsRequest request = updateRequest()
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4")).build();
    Recorder<NewsProto.NewsItem> first = new Recorder<>();
    Recorder<NewsProto.NewsItem> second = new Recorder<>();

    service.update(request, first);
    service.update(request, second);

    assertNull(second.error);
    assertEquals(first.value.getTitle(), second.value.getTitle());
    assertEquals(first.value.getFilesList(), second.value.getFilesList());
  }

  @Test
  void updateGivesNotFoundForAMissingId() {
    when(news.findById(5)).thenReturn(Optional.empty());
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest().build(), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
    verify(news, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsAMissingTitle() {
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(NewsProto.UpdateNewsRequest.newBuilder()
        .setId(5).setText(text("Body")).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(news, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsAFileWithoutStoredNameAndChangesNothing() {
    NewsItem stored = item();
    when(news.findById(5)).thenReturn(Optional.of(stored));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest().addFiles(file("a.png", "", "image/png")).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    assertEquals("Launch", stored.getTitleEn());
    assertEquals(1, stored.getFiles().size());
    verify(news, never()).saveAndFlush(any());
  }

  @Test
  void deleteRemovesTheItem() {
    NewsItem stored = item();
    when(news.findById(5)).thenReturn(Optional.of(stored));
    Recorder<Empty> out = new Recorder<>();

    service.delete(NewsProto.NewsId.newBuilder().setId(5).build(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    verify(news).delete(stored);
  }

  @Test
  void deleteOfAMissingIdIsNotAnError() {
    when(news.findById(5)).thenReturn(Optional.empty());
    Recorder<Empty> out = new Recorder<>();

    service.delete(NewsProto.NewsId.newBuilder().setId(5).build(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    verify(news, never()).delete(any());
  }

  @Test
  void deleteReportsInternalWhenTheStoreFails() {
    when(news.findById(5)).thenReturn(Optional.of(item()));
    org.mockito.Mockito.doThrow(new RuntimeException("db down")).when(news).delete(any());
    Recorder<Empty> out = new Recorder<>();

    service.delete(NewsProto.NewsId.newBuilder().setId(5).build(), out);

    assertEquals(Status.Code.INTERNAL, out.code());
  }

  @Test
  void updateRejectsTheSameStoredFileTwice() {
    NewsItem stored = item();
    when(news.findById(5)).thenReturn(Optional.of(stored));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest()
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(news, never()).saveAndFlush(any());
  }

  @Test
  void updateKeepsTheExistingLinkOfAKeptFile() {
    NewsItem stored = item();
    var keptLink = stored.getFiles().get(0);
    when(news.findById(5)).thenReturn(Optional.of(stored));
    when(news.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
    Recorder<NewsProto.NewsItem> out = new Recorder<>();

    service.update(updateRequest()
        .addFiles(file("a.png", "aaa-a.png", "image/png"))
        .addFiles(file("b.mp4", "bbb-b.mp4", "video/mp4"))
        .build(), out);

    assertNull(out.error);
    assertTrue(stored.getFiles().get(0) == keptLink);
    assertEquals(2, stored.getFiles().size());
  }
}