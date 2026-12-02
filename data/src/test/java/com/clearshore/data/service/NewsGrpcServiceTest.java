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
}