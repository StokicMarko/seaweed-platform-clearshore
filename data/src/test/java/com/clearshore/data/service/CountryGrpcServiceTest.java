package com.clearshore.data.service;

import com.clearshore.data.entity.Country;
import com.clearshore.data.entity.CountryDeployment;
import com.clearshore.data.generated.CommonProto;
import com.clearshore.data.generated.CountryProto;
import com.clearshore.data.repository.CountryDeploymentRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import org.junit.jupiter.api.Test;
import org.springframework.dao.DataIntegrityViolationException;

import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class CountryGrpcServiceTest {

  private final CountryDeploymentRepository deployments = mock(CountryDeploymentRepository.class);
  private final CountryGrpcService service = new CountryGrpcService(deployments);

  private static CountryDeployment deployment(String code, String name, double km, int devices, String photo) {
    return new CountryDeployment(new Country(code, name, name + " es", name + " fr"),
        km, devices, photo, "Info", "Info es", "Info fr");
  }

  private static CommonProto.LocalizedText text(String en, String es, String fr) {
    return CommonProto.LocalizedText.newBuilder().setEn(en).setEs(es).setFr(fr).build();
  }

  private static CountryProto.UpdateCountryDeploymentRequest.Builder request() {
    return CountryProto.UpdateCountryDeploymentRequest.newBuilder()
        .setId(3)
        .setKilometersOfMesh(12.5)
        .setNumberOfDevices(40)
        .setInfo(text("New", "Nuevo", "Nouveau"));
  }

  private void found(CountryDeployment deployment) {
    when(deployments.findById(3)).thenReturn(Optional.of(deployment));
    when(deployments.saveAndFlush(any())).thenAnswer(i -> i.getArgument(0));
  }

  @Test
  void getManyReturnsEveryCountryAlsoAtZero() {
    when(deployments.findAllByOrderByCountryNameEnAsc()).thenReturn(List.of(
        deployment("DK", "Denmark", 0, 0, null),
        deployment("ES", "Spain", 10.25, 4, "aaa-a.png")));
    Recorder<CountryProto.CountryDeploymentList> out = new Recorder<>();

    service.getMany(Empty.getDefaultInstance(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    assertEquals(2, out.value.getItemsCount());
    CountryProto.CountryDeployment first = out.value.getItems(0);
    assertEquals("DK", first.getCountryCode());
    assertEquals("Denmark", first.getName().getEn());
    assertEquals(0.0, first.getKilometersOfMesh());
    assertEquals(0, first.getNumberOfDevices());
    assertFalse(first.hasPhotoStoredFileName());
    assertEquals("aaa-a.png", out.value.getItems(1).getPhotoStoredFileName());
    assertEquals(10.25, out.value.getItems(1).getKilometersOfMesh());
  }

  @Test
  void updateReplacesAllTheData() {
    found(deployment("ES", "Spain", 10.25, 4, "old.png"));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().setPhotoStoredFileName("new.png").build(), out);

    assertNull(out.error);
    assertTrue(out.completed);
    assertEquals(12.5, out.value.getKilometersOfMesh());
    assertEquals(40, out.value.getNumberOfDevices());
    assertEquals("new.png", out.value.getPhotoStoredFileName());
    assertEquals("Nuevo", out.value.getInfo().getEs());
    assertEquals("Spain", out.value.getName().getEn());
    verify(deployments).saveAndFlush(any());
  }

  @Test
  void updateWithoutPhotoRemovesThePhoto() {
    found(deployment("ES", "Spain", 10.25, 4, "old.png"));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().build(), out);

    assertNull(out.error);
    assertFalse(out.value.hasPhotoStoredFileName());
  }

  @Test
  void updateAcceptsEmptyInfoAndZeroValues() {
    found(deployment("ES", "Spain", 10.25, 4, "old.png"));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(CountryProto.UpdateCountryDeploymentRequest.newBuilder().setId(3).build(), out);

    assertNull(out.error);
    assertEquals(0.0, out.value.getKilometersOfMesh());
    assertEquals(0, out.value.getNumberOfDevices());
    assertEquals("", out.value.getInfo().getEn());
    assertEquals("", out.value.getInfo().getFr());
  }

  @Test
  void repeatingTheSameUpdateGivesTheSameResult() {
    found(deployment("ES", "Spain", 10.25, 4, "old.png"));
    CountryProto.UpdateCountryDeploymentRequest same = request().setPhotoStoredFileName("new.png").build();
    Recorder<CountryProto.CountryDeployment> first = new Recorder<>();
    Recorder<CountryProto.CountryDeployment> second = new Recorder<>();

    service.update(same, first);
    service.update(same, second);

    assertNull(second.error);
    assertEquals(first.value.getKilometersOfMesh(), second.value.getKilometersOfMesh());
    assertEquals(first.value.getNumberOfDevices(), second.value.getNumberOfDevices());
    assertEquals(first.value.getPhotoStoredFileName(), second.value.getPhotoStoredFileName());
    assertEquals(first.value.getInfo(), second.value.getInfo());
  }

  @Test
  void updateOfAnUnknownIdIsNotFound() {
    when(deployments.findById(3)).thenReturn(Optional.empty());
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().build(), out);

    assertEquals(Status.Code.NOT_FOUND, out.code());
    verify(deployments, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsNegativeKilometers() {
    found(deployment("ES", "Spain", 10.25, 4, null));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().setKilometersOfMesh(-1).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(deployments, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsKilometersThatDoNotFitTheColumn() {
    found(deployment("ES", "Spain", 10.25, 4, null));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().setKilometersOfMesh(1_000_000).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(deployments, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsNegativeDevices() {
    found(deployment("ES", "Spain", 10.25, 4, null));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().setNumberOfDevices(-1).build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(deployments, never()).saveAndFlush(any());
  }

  @Test
  void updateRejectsABlankPhotoName() {
    found(deployment("ES", "Spain", 10.25, 4, null));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().setPhotoStoredFileName("  ").build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
    verify(deployments, never()).saveAndFlush(any());
  }

  @Test
  void updateMapsADatabaseConstraintErrorToInvalidArgument() {
    found(deployment("ES", "Spain", 10.25, 4, null));
    when(deployments.saveAndFlush(any())).thenThrow(new DataIntegrityViolationException("check failed"));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().build(), out);

    assertEquals(Status.Code.INVALID_ARGUMENT, out.code());
  }

  @Test
  void updateMapsAnUnexpectedErrorToInternal() {
    when(deployments.findById(3)).thenThrow(new IllegalStateException("db down"));
    Recorder<CountryProto.CountryDeployment> out = new Recorder<>();

    service.update(request().build(), out);

    assertEquals(Status.Code.INTERNAL, out.code());
  }
}